using FluentAssertions;
using Platform.Domain.Enums;
using Platform.Infrastructure.Storage;

namespace Platform.Api.IntegrationTests.Unit;

public sealed class LocalFileStoreTests : IDisposable
{
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), $"job-platform-tests-{Guid.NewGuid():N}");

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "NFR-SEC-04")]
    public async Task Should_SaveReadAndDeleteUnderTenantPurposePath_When_UsingLocalFileStore()
    {
        // Arrange
        var store = new LocalFileStore(_tempRoot);
        byte[] payload = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01, 0x02];
        await using var input = new MemoryStream(payload);

        // Act
        var saved = await store.SaveAsync(42, FilePurpose.LOGO, input);

        // Assert
        saved.StorageKey.Should().StartWith("tenant-42/logo/");
        saved.SizeBytes.Should().Be(payload.Length);
        saved.Sha256.Should().HaveLength(64);

        await using (var read = await store.OpenReadAsync(saved.StorageKey))
        {
            read.Should().NotBeNull();
            using var ms = new MemoryStream();
            await read!.CopyToAsync(ms);
            ms.ToArray().Should().Equal(payload);
        }

        await store.DeleteAsync(saved.StorageKey);
        var afterDelete = await store.OpenReadAsync(saved.StorageKey);
        afterDelete.Should().BeNull();
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }
}
