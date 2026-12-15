using System.Text;
using Platform.Application.Common.Interfaces;
using Platform.Domain.Entities;
using Platform.Domain.Exceptions;

namespace Platform.Application.Features.LinkedIn;

public sealed class LinkedInConnectionService : ILinkedInConnectionService
{
    private readonly ILinkedInRepository _repository;
    private readonly ILinkedInOAuthClient _oauthClient;
    private readonly ISecretEncryptionService _encryption;
    private readonly ITenantContext _tenantContext;
    private readonly IAuditLogger _auditLogger;
    private readonly IClock _clock;

    public LinkedInConnectionService(
        ILinkedInRepository repository,
        ILinkedInOAuthClient oauthClient,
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

    public async Task<LinkedInConnectionStatusDto> GetStatusAsync(CancellationToken ct = default)
    {
        var conn = await _repository.GetConnectionAsync(ct);
        return new LinkedInConnectionStatusDto(
            _oauthClient.IsConfigured,
            conn is not null,
            conn?.DisplayName,
            conn?.AccountEmail,
            conn?.ConnectedAt,
            conn?.AccessTokenExpiresAt);
    }

    public async Task<LinkedInConnectUrlDto> CreateConnectUrlAsync(
        string actor,
        string? ip,
        CancellationToken ct = default)
    {
        var tenantId = RequireTenantId();
        if (!_oauthClient.IsConfigured)
        {
            throw new DomainException(
                "LINKEDIN_OAUTH_NOT_CONFIGURED",
                "LinkedIn OAuth credentials are not configured on the server.",
                409);
        }

        var rawState = $"{tenantId}|{actor}|{_clock.UtcNow.Ticks}";
        var encrypted = _encryption.Encrypt(rawState);
        var encodedState = Base64UrlEncode(Encoding.UTF8.GetBytes(encrypted));
        var url = _oauthClient.BuildAuthorizationUrl(encodedState);

        await _auditLogger.LogAsync(
            actor,
            "LINKEDIN_CONNECT_STARTED",
            "LinkedInConnection",
            tenantId.ToString(),
            new { tenantId },
            ip,
            ct);

        return new LinkedInConnectUrlDto(url);
    }

    public async Task<LinkedInConnectionStatusDto> HandleCallbackAsync(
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
                throw new DomainException("OAUTH_STATE_EXPIRED", "LinkedIn sign-in session expired. Please try connecting again.", 400);
            }

            actor = parts[1];
        }
        catch (DomainException)
        {
            throw;
        }
        catch (Exception)
        {
            throw new DomainException("INVALID_OAUTH_STATE", "Invalid or tampered LinkedIn OAuth state.", 400);
        }

        if (_tenantContext.TenantId is null)
        {
            _tenantContext.SetTenant(tenantId, string.Empty);
        }

        var tokenResult = await _oauthClient.ExchangeCodeAsync(code, ct);
        var existing = await _repository.GetConnectionForTenantAsync(tenantId, ct);

        var entity = existing ?? new LinkedInConnection { TenantId = tenantId };
        entity.MemberId = tokenResult.MemberId;
        entity.DisplayName = tokenResult.DisplayName;
        entity.AccountEmail = tokenResult.AccountEmail;
        entity.EncryptedAccessToken = _encryption.Encrypt(tokenResult.AccessToken);
        if (!string.IsNullOrWhiteSpace(tokenResult.RefreshToken))
        {
            entity.EncryptedRefreshToken = _encryption.Encrypt(tokenResult.RefreshToken);
        }

        entity.AccessTokenExpiresAt = tokenResult.AccessTokenExpiresAt;
        entity.ConnectedAt = _clock.UtcNow;

        await _repository.UpsertConnectionAsync(entity, ct);
        await _repository.SaveChangesAsync(ct);

        await _auditLogger.LogAsync(
            actor,
            "LINKEDIN_CONNECTED",
            "LinkedInConnection",
            tenantId.ToString(),
            new { entity.DisplayName, entity.AccountEmail },
            null,
            ct);

        return new LinkedInConnectionStatusDto(
            _oauthClient.IsConfigured,
            true,
            entity.DisplayName,
            entity.AccountEmail,
            entity.ConnectedAt,
            entity.AccessTokenExpiresAt);
    }

    public async Task DisconnectAsync(string actor, string? ip, CancellationToken ct = default)
    {
        var tenantId = RequireTenantId();
        var conn = await _repository.GetConnectionAsync(ct);
        if (conn is null)
        {
            return;
        }

        await _repository.DeleteConnectionAsync(conn, ct);
        await _repository.SaveChangesAsync(ct);

        await _auditLogger.LogAsync(
            actor,
            "LINKEDIN_DISCONNECTED",
            "LinkedInConnection",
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
