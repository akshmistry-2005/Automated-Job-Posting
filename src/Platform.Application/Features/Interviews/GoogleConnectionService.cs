using System.Text;
using Platform.Application.Common.Interfaces;
using Platform.Domain.Entities;
using Platform.Domain.Exceptions;

namespace Platform.Application.Features.Interviews;

public sealed class GoogleConnectionService : IGoogleConnectionService
{
    private readonly IGoogleAndInterviewRepository _repository;
    private readonly IGoogleOAuthClient _oauthClient;
    private readonly ISecretEncryptionService _encryption;
    private readonly ITenantContext _tenantContext;
    private readonly IAuditLogger _auditLogger;
    private readonly IClock _clock;

    public GoogleConnectionService(
        IGoogleAndInterviewRepository repository,
        IGoogleOAuthClient oauthClient,
        ISecretEncryptionService encryption,
        ITenantContext tenantContext,
        IAuditLogger auditLogger,
        IClock clock)
    {
        _repository = repository;
        _oauthClient = oauthClient;
        _encryption = encryption;
        _tenantContext = tenantContext;
        _auditLogger = auditLogger;
        _clock = clock;
    }

    public async Task<GoogleConnectionStatusDto> GetStatusAsync(CancellationToken ct = default)
    {
        var conn = await _repository.GetGoogleConnectionAsync(ct);
        return new GoogleConnectionStatusDto(
            _oauthClient.IsConfigured,
            conn is not null,
            conn?.AccountEmail,
            conn?.ConnectedAt);
    }

    public async Task<GoogleConnectUrlDto> CreateConnectUrlAsync(
        string actor,
        string? ip,
        CancellationToken ct = default)
    {
        var tenantId = RequireTenantId();
        if (!_oauthClient.IsConfigured)
        {
            throw new DomainException(
                "GOOGLE_OAUTH_NOT_CONFIGURED",
                "Google OAuth credentials are not configured on the server.",
                409);
        }

        var rawState = $"{tenantId}|{actor}|{_clock.UtcNow.Ticks}";
        var encrypted = _encryption.Encrypt(rawState);
        var encodedState = Base64UrlEncode(Encoding.UTF8.GetBytes(encrypted));
        var url = _oauthClient.BuildAuthorizationUrl(encodedState, forceConsent: true);

        await _auditLogger.LogAsync(
            actor,
            "GOOGLE_CONNECT_STARTED",
            "GoogleConnection",
            tenantId.ToString(),
            new { tenantId },
            ip,
            ct);

        return new GoogleConnectUrlDto(url);
    }

    public async Task<GoogleConnectionStatusDto> HandleCallbackAsync(
        string code,
        string state,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(state))
        {
            throw new DomainException("INVALID_OAUTH_CALLBACK", "Authorization code and state are required.", 400);
        }

        long tenantId;
        string actor;
        try
        {
            var cipherState = Encoding.UTF8.GetString(Base64UrlDecode(state));
            var raw = _encryption.Decrypt(cipherState);
            var parts = raw.Split('|');
            if (parts.Length < 3 || !long.TryParse(parts[0], out tenantId) || !long.TryParse(parts[2], out var ticks))
            {
                throw new InvalidOperationException("Malformed OAuth state payload.");
            }

            var issuedAt = new DateTime(ticks, DateTimeKind.Utc);
            if ((_clock.UtcNow - issuedAt) > TimeSpan.FromMinutes(20))
            {
                throw new DomainException("OAUTH_STATE_EXPIRED", "Google sign-in session expired. Please try connecting again.", 400);
            }

            actor = parts[1];
        }
        catch (DomainException)
        {
            throw;
        }
        catch (Exception)
        {
            throw new DomainException("INVALID_OAUTH_STATE", "Invalid or tampered Google OAuth state.", 400);
        }

        if (_tenantContext.TenantId is null)
        {
            _tenantContext.SetTenant(tenantId, string.Empty);
        }

        var tokenResult = await _oauthClient.ExchangeCodeAsync(code, ct);
        var existing = await _repository.GetGoogleConnectionForTenantAsync(tenantId, ct);

        string encryptedRefreshToken;
        if (!string.IsNullOrWhiteSpace(tokenResult.RefreshToken))
        {
            encryptedRefreshToken = _encryption.Encrypt(tokenResult.RefreshToken);
        }
        else if (existing is not null && !string.IsNullOrWhiteSpace(existing.EncryptedRefreshToken))
        {
            encryptedRefreshToken = existing.EncryptedRefreshToken;
        }
        else
        {
            throw new DomainException(
                "MISSING_REFRESH_TOKEN",
                "Google did not return a refresh token. Please click Reconnect and grant offline access.",
                400);
        }

        var entity = existing ?? new GoogleConnection { TenantId = tenantId };
        entity.AccountEmail = tokenResult.AccountEmail;
        entity.EncryptedRefreshToken = encryptedRefreshToken;
        entity.ConnectedAt = _clock.UtcNow;

        await _repository.UpsertGoogleConnectionAsync(entity, ct);
        await _repository.SaveChangesAsync(ct);

        await _auditLogger.LogAsync(
            actor,
            "GOOGLE_CONNECTED",
            "GoogleConnection",
            tenantId.ToString(),
            new { accountEmail = entity.AccountEmail },
            null,
            ct);

        return new GoogleConnectionStatusDto(_oauthClient.IsConfigured, true, entity.AccountEmail, entity.ConnectedAt);
    }

    public async Task DisconnectAsync(string actor, string? ip, CancellationToken ct = default)
    {
        var tenantId = RequireTenantId();
        var conn = await _repository.GetGoogleConnectionAsync(ct);
        if (conn is null)
        {
            return;
        }

        await _repository.DeleteGoogleConnectionAsync(conn, ct);
        await _repository.SaveChangesAsync(ct);

        await _auditLogger.LogAsync(
            actor,
            "GOOGLE_DISCONNECTED",
            "GoogleConnection",
            tenantId.ToString(),
            new { tenantId },
            ip,
            ct);
    }

    private long RequireTenantId() =>
        _tenantContext.TenantId
        ?? throw new DomainException("TENANT_NOT_FOUND", "Tenant was not found.", 404);

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string input)
    {
        var padded = input.Replace('-', '+').Replace('_', '/');
        switch (padded.Length % 4)
        {
            case 2: padded += "=="; break;
            case 3: padded += "="; break;
        }

        return Convert.FromBase64String(padded);
    }
}
