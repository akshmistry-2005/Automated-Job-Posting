using Platform.Domain.Enums;

namespace Platform.Application.Common.Interfaces;

public sealed record StoredFileResult(string StorageKey, long SizeBytes, string Sha256);

public interface IFileStore
{
    Task<StoredFileResult> SaveAsync(long tenantId, FilePurpose purpose, Stream content, CancellationToken ct = default);
    Task<Stream?> OpenReadAsync(string storageKey, CancellationToken ct = default);
    Task DeleteAsync(string storageKey, CancellationToken ct = default);
}
