namespace Grievance.Application.Files;

public sealed record ManagedStoredFile(
    string Id,
    string StoredName,
    long SizeBytes,
    string Sha256,
    string MimeType,
    string ScanStatus,
    string StorageStatus,
    string ScanEngine,
    string ScanResult);

public interface IManagedFileStorage
{
    Task<ManagedStoredFile> StoreAsync(string originalName, string contentType, byte[] bytes, CancellationToken cancellationToken);
    string OpenApproved(string storedName, string? expectedSha256);
}
