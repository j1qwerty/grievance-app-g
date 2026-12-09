using System.Net.Sockets;
using System.Security.Cryptography;

namespace Grievance.Infrastructure.Files;

public sealed record StoredDocument(string Id, string OriginalName, string MimeType, long SizeBytes, string Visibility, string ScanStatus);

public sealed class FileService(IDb db, AppOptions options, CaseService cases) : IManagedFileStorage
{
    private static readonly IReadOnlyDictionary<string, string[]> Allowed = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = ["application/pdf"],
        [".jpg"] = ["image/jpeg"],
        [".jpeg"] = ["image/jpeg"],
        [".png"] = ["image/png"],
        [".gif"] = ["image/gif"],
        [".svg"] = ["image/svg+xml"],
        [".bmp"] = ["image/bmp"],
        [".webp"] = ["image/webp"],
        [".tiff"] = ["image/tiff"],
        [".tif"] = ["image/tiff"],
        [".doc"] = ["application/msword"],
        [".docx"] = ["application/vnd.openxmlformats-officedocument.wordprocessingml.document"],
        [".ppt"] = ["application/vnd.ms-powerpoint"],
        [".pptx"] = ["application/vnd.openxmlformats-officedocument.presentationml.presentation"],
        [".xls"] = ["application/vnd.ms-excel"],
        [".xlsx"] = ["application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"],
        [".csv"] = ["text/csv", "text/comma-separated-values", "application/csv"],
        [".txt"] = ["text/plain"],
        [".rtf"] = ["application/rtf"],
        [".mp3"] = ["audio/mpeg"],
        [".wav"] = ["audio/wav"],
        [".ogg"] = ["audio/ogg"],
        [".wma"] = ["audio/x-ms-wma"],
        [".aac"] = ["audio/aac"],
        [".m4a"] = ["audio/mp4"],
        [".flac"] = ["audio/flac"],
        [".mp4"] = ["video/mp4"],
        [".webm"] = ["video/webm"],
        [".avi"] = ["video/x-msvideo"],
        [".mov"] = ["video/quicktime"],
        [".wmv"] = ["video/x-ms-wmv"],
        [".mkv"] = ["video/x-matroska"],
        [".mpeg"] = ["video/mpeg"],
        [".3gp"] = ["video/3gpp"]
    };

    public async Task<StoredDocument> StoreAsync(string grievanceId, IFormFile file, string visibility, string documentType, string? internalUserId, string? publicUserId, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!Allowed.TryGetValue(extension, out var mimeTypes) || !mimeTypes.Contains(file.ContentType, StringComparer.OrdinalIgnoreCase))
            throw new AppException(400, "The file extension or MIME type is not allowed.", "INVALID_FILE_TYPE");
        var maxBytes = (long)(options.MaxUploadMb * 1024 * 1024);
        if (file.Length > maxBytes) throw new AppException(413, $"File exceeds {options.MaxUploadMb} MB limit.", "FILE_TOO_LARGE");
        await using var input = file.OpenReadStream();
        using var memory = new MemoryStream();
        await input.CopyToAsync(memory, cancellationToken);
        var bytes = memory.ToArray();
        if (bytes.LongLength > maxBytes) throw new AppException(413, $"File exceeds {options.MaxUploadMb} MB limit.", "FILE_TOO_LARGE");

        var quarantine = Path.Combine(options.AbsoluteStoragePath, "quarantine");
        var approved = Path.Combine(options.AbsoluteStoragePath, "approved");
        Directory.CreateDirectory(quarantine); Directory.CreateDirectory(approved);
        var id = Ids.New("DOC"); var storedName = id + extension;
        var quarantinePath = Path.Combine(quarantine, storedName); var approvedPath = Path.Combine(approved, storedName);
        await File.WriteAllBytesAsync(quarantinePath, bytes, cancellationToken);
        var hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        ScanResult result;
        try { result = await ScanAsync(bytes, cancellationToken); }
        catch (Exception exception)
        {
            db.Execute("INSERT INTO documents (id,grievance_id,uploaded_by_internal_user_id,uploaded_by_public_user_id,original_name,stored_name,mime_type,size_bytes,sha256,document_type,visibility,scan_status,scan_engine,scan_result,scanned_at,storage_status) VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,CURRENT_TIMESTAMP,?)",
                id, grievanceId, internalUserId, publicUserId, file.FileName, storedName, file.ContentType, bytes.Length, hash, documentType, visibility, "SCAN_FAILED", "CLAMAV", exception.Message, "QUARANTINED");
            throw new AppException(503, "File scanning is unavailable. The file remains quarantined and cannot be downloaded.", "SCANNER_UNAVAILABLE");
        }
        if (!result.Clean)
        {
            db.Execute("INSERT INTO documents (id,grievance_id,uploaded_by_internal_user_id,uploaded_by_public_user_id,original_name,stored_name,mime_type,size_bytes,sha256,document_type,visibility,scan_status,scan_engine,scan_result,scanned_at,storage_status) VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,CURRENT_TIMESTAMP,?)",
                id, grievanceId, internalUserId, publicUserId, file.FileName, storedName, file.ContentType, bytes.Length, hash, documentType, visibility, "INFECTED", result.Engine, result.Result, "BLOCKED");
            throw new AppException(400, "The uploaded file was rejected by malware scanning.", "INFECTED_FILE");
        }
        File.Move(quarantinePath, approvedPath, false);
        db.Execute("INSERT INTO documents (id,grievance_id,uploaded_by_internal_user_id,uploaded_by_public_user_id,original_name,stored_name,mime_type,size_bytes,sha256,document_type,visibility,scan_status,scan_engine,scan_result,scanned_at,storage_status) VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,CURRENT_TIMESTAMP,?)",
            id, grievanceId, internalUserId, publicUserId, file.FileName, storedName, file.ContentType, bytes.Length, hash, documentType, visibility, "CLEAN", result.Engine, result.Result, "APPROVED");
        cases.AddHistory(grievanceId, "CASE_DOCUMENT_UPLOADED", new Dictionary<string, object?>
        {
            ["internalMessage"] = $"Document uploaded: {file.FileName}",
            ["publicMessage"] = visibility == "PUBLIC" ? "A supporting document was added." : null,
            ["isPublicVisible"] = visibility == "PUBLIC",
            ["actorInternalUserId"] = internalUserId,
            ["actorPublicUserId"] = publicUserId,
            ["metadata"] = new { documentId = id }
        });
        return new StoredDocument(id, file.FileName, file.ContentType, bytes.LongLength, visibility, "CLEAN");
    }

    public async Task<ManagedStoredFile> StoreAsync(string originalName, string contentType, byte[] bytes, CancellationToken cancellationToken)
        => await StoreBytesCoreAsync(originalName, contentType, bytes, cancellationToken);

    public string OpenApproved(string storedName, string? expectedSha256) => VerifyIntegrity(ResolveApprovedPath(storedName), expectedSha256);

    public (Dictionary<string, object?> Row, string Path) Open(string documentId)
    {
        var row = db.One("SELECT * FROM documents WHERE id=? AND storage_status='APPROVED' AND scan_status='CLEAN'", documentId)
                  ?? throw new AppException(404, "Document not found or not approved.", "DOCUMENT_NOT_AVAILABLE");
        var storedName = Convert.ToString(row["stored_name"], CultureInfo.InvariantCulture) ?? string.Empty;
        var path = VerifyIntegrity(ResolveApprovedPath(storedName), Convert.ToString(row["sha256"], CultureInfo.InvariantCulture));
        return (row, path);
    }

    /// <summary>
    /// Recomputes the stored SHA-256 and refuses the file when it no longer matches the value captured
    /// at upload/scan time. Every approved download goes through here, whatever the calling service:
    /// path hardening alone only proves the file is the one the record names, not that its bytes are
    /// the ones that were approved. Callers must pass the recorded hash; a missing or malformed one
    /// fails closed rather than skipping the check.
    /// </summary>
    private static string VerifyIntegrity(string path, string? expectedHash)
    {
        if (string.IsNullOrWhiteSpace(expectedHash) || expectedHash.Length != 64 || !expectedHash.All(Uri.IsHexDigit))
            throw AppException.NotFound("Document file is not available.");

        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            var actualHash = Convert.ToHexString(SHA256.HashData(stream));
            if (!string.Equals(actualHash, expectedHash, StringComparison.OrdinalIgnoreCase))
                throw AppException.NotFound("Document file is not available.");
        }
        catch (IOException)
        {
            throw AppException.NotFound("Document file is not available.");
        }
        catch (UnauthorizedAccessException)
        {
            throw AppException.NotFound("Document file is not available.");
        }

        return path;
    }

    private string ResolveApprovedPath(string storedName)
    {
        var safeName = Path.GetFileName(storedName);
        if (string.IsNullOrWhiteSpace(safeName) || !string.Equals(safeName, storedName, StringComparison.Ordinal))
            throw AppException.NotFound("Document file is not available.");

        var approvedDirectory = Path.Combine(options.AbsoluteStoragePath, "approved");
        if (!Directory.Exists(approvedDirectory))
            throw AppException.NotFound("Document file is not available.");

        try
        {
            var directoryAttributes = File.GetAttributes(approvedDirectory);
            if ((directoryAttributes & FileAttributes.Directory) == 0 ||
                (directoryAttributes & FileAttributes.ReparsePoint) != 0)
                throw AppException.NotFound("Document file is not available.");
        }
        catch (IOException)
        {
            throw AppException.NotFound("Document file is not available.");
        }
        catch (UnauthorizedAccessException)
        {
            throw AppException.NotFound("Document file is not available.");
        }

        var path = Path.Combine(approvedDirectory, safeName);
        if (!File.Exists(path))
            throw AppException.NotFound("Document file is not available.");

        try
        {
            var attributes = File.GetAttributes(path);
            if ((attributes & FileAttributes.ReparsePoint) != 0 ||
                (attributes & FileAttributes.Directory) != 0)
                throw AppException.NotFound("Document file is not available.");
        }
        catch (IOException)
        {
            throw AppException.NotFound("Document file is not available.");
        }
        catch (UnauthorizedAccessException)
        {
            throw AppException.NotFound("Document file is not available.");
        }

        var approvedRoot = Path.GetFullPath(approvedDirectory)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var fullPath = Path.GetFullPath(path);
        var rootPrefix = approvedRoot + Path.DirectorySeparatorChar;
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (!fullPath.StartsWith(rootPrefix, comparison))
            throw AppException.NotFound("Document file is not available.");

        return path;
    }

    private async Task<ManagedStoredFile> StoreBytesCoreAsync(string originalName, string contentType, byte[] bytes, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(originalName).ToLowerInvariant();
        if (!Allowed.TryGetValue(extension, out var mimeTypes) || !mimeTypes.Contains(contentType, StringComparer.OrdinalIgnoreCase))
            throw new AppException(400, "The file extension or MIME type is not allowed.", "INVALID_FILE_TYPE");
        var maxBytes = (long)(options.MaxUploadMb * 1024 * 1024);
        if (bytes.LongLength > maxBytes) throw new AppException(413, $"File exceeds {options.MaxUploadMb} MB limit.", "FILE_TOO_LARGE");

        var quarantine = Path.Combine(options.AbsoluteStoragePath, "quarantine");
        var approved = Path.Combine(options.AbsoluteStoragePath, "approved");
        Directory.CreateDirectory(quarantine);
        Directory.CreateDirectory(approved);

        var id = Ids.New("FIL");
        var storedName = id + extension;
        var quarantinePath = Path.Combine(quarantine, storedName);
        var approvedPath = Path.Combine(approved, storedName);
        await File.WriteAllBytesAsync(quarantinePath, bytes, cancellationToken);
        var hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

        ScanResult result;
        try
        {
            result = await ScanAsync(bytes, cancellationToken);
        }
        catch (Exception exception)
        {
            throw new AppException(503, "File scanning is unavailable. The file remains quarantined and cannot be downloaded.", "SCANNER_UNAVAILABLE");
        }

        if (!result.Clean)
        {
            TryDelete(quarantinePath);
            throw new AppException(400, "The uploaded file was rejected by malware scanning.", "INFECTED_FILE");
        }

        File.Move(quarantinePath, approvedPath, false);
        return new ManagedStoredFile(id, storedName, bytes.LongLength, hash, contentType, "CLEAN", "APPROVED", result.Engine, result.Result);
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }

    private async Task<ScanResult> ScanAsync(byte[] bytes, CancellationToken cancellationToken)
    {
        if (!options.IsProduction && options.DevFileScanner == "allow") return new ScanResult(true, "DEVELOPMENT_ALLOW_SCANNER", "Allowed only because DEV_FILE_SCANNER=allow.");
        using var tcp = new TcpClient();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        await tcp.ConnectAsync(options.ClamAvHost, options.ClamAvPort, timeout.Token);
        await using var stream = tcp.GetStream();
        await stream.WriteAsync("zINSTREAM\0"u8.ToArray(), timeout.Token);
        var size = BitConverter.GetBytes(System.Net.IPAddress.HostToNetworkOrder(bytes.Length));
        await stream.WriteAsync(size, timeout.Token);
        await stream.WriteAsync(bytes, timeout.Token);
        await stream.WriteAsync(new byte[4], timeout.Token);
        using var response = new MemoryStream();
        var buffer = new byte[1024];
        int read;
        while ((read = await stream.ReadAsync(buffer, timeout.Token)) > 0) response.Write(buffer, 0, read);
        var text = System.Text.Encoding.UTF8.GetString(response.ToArray()).Replace("\0", string.Empty).Trim();
        return new ScanResult(text.Contains("OK", StringComparison.Ordinal), "CLAMAV", text);
    }

    private sealed record ScanResult(bool Clean, string Engine, string Result);
}
