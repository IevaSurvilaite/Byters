using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;

namespace LinkSpace.Api.Messaging;

public sealed class AttachmentStorageOptions
{
    public string RootPath { get; init; } = "App_Data/attachments";
}

public interface IAttachmentStorage
{
    Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken);
    Task DeleteAsync(string storageKey, CancellationToken cancellationToken);
    Stream OpenRead(string storageKey);
}

public sealed class FileSystemAttachmentStorage : IAttachmentStorage
{
    private readonly string _rootPath;

    public FileSystemAttachmentStorage(
        IOptions<AttachmentStorageOptions> options,
        IWebHostEnvironment environment)
    {
        var rootPath = options.Value.RootPath;
        _rootPath = Path.GetFullPath(
            Path.IsPathRooted(rootPath)
                ? rootPath
                : Path.Combine(environment.ContentRootPath, rootPath));
    }

    public async Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_rootPath);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(
                _rootPath,
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        var storageKey = Guid.NewGuid().ToString("N");
        var path = GetPath(storageKey);
        var created = false;

        try
        {
            await using var source = file.OpenReadStream();
            var fileOptions = new FileStreamOptions
            {
                Mode = FileMode.CreateNew,
                Access = FileAccess.Write,
                Share = FileShare.None,
                BufferSize = 81920,
                Options = FileOptions.Asynchronous | FileOptions.SequentialScan
            };
            if (!OperatingSystem.IsWindows())
            {
                fileOptions.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            }

            await using var destination = new FileStream(path, fileOptions);
            created = true;

            var buffer = new byte[81920];
            long totalBytes = 0;
            while (true)
            {
                var bytesRead = await source.ReadAsync(buffer, cancellationToken);
                if (bytesRead == 0)
                {
                    break;
                }

                totalBytes += bytesRead;
                if (totalBytes > MessageConstants.MaxAttachmentSizeBytes)
                {
                    throw new AttachmentTooLargeException();
                }

                await destination.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
            }

            if (totalBytes != file.Length)
            {
                throw new IOException("The uploaded file length did not match its parsed length.");
            }

            return storageKey;
        }
        catch (Exception writeException)
        {
            try
            {
                if (created)
                {
                    File.Delete(path);
                }
            }
            catch (Exception cleanupException)
            {
                throw new AggregateException(
                    "The failed attachment upload could not be removed from storage.",
                    writeException,
                    cleanupException);
            }

            throw;
        }
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        File.Delete(GetPath(storageKey));
        return Task.CompletedTask;
    }

    public Stream OpenRead(string storageKey) =>
        new FileStream(
            GetPath(storageKey),
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            81920,
            FileOptions.Asynchronous | FileOptions.SequentialScan);

    private string GetPath(string storageKey)
    {
        if (!Guid.TryParseExact(storageKey, "N", out _))
        {
            throw new InvalidOperationException("The attachment storage key is invalid.");
        }

        return Path.Combine(_rootPath, storageKey);
    }
}

internal sealed record ValidatedAttachment(
    string FileName,
    long SizeBytes,
    string ContentType);

internal static class AttachmentFileValidator
{
    private static readonly HashSet<string> ExecutableExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".app", ".apk", ".appx", ".appxbundle", ".asp", ".aspx", ".bat", ".bash", ".cgi",
        ".class", ".cmd", ".com", ".command", ".cpl", ".dll", ".dmg", ".drv", ".exe", ".fish",
        ".hta", ".jar", ".js", ".jse", ".jsp", ".lnk", ".msi", ".msix", ".msixbundle", ".msp",
        ".php", ".php3", ".php5", ".pif", ".ps1", ".psd1", ".psm1", ".py", ".rb", ".reg",
        ".scr", ".sh", ".so", ".sys", ".vbe", ".vbs", ".wasm", ".ws", ".wsf", ".wsh", ".xll",
        ".zsh"
    };

    public static async Task<ValidatedAttachment> ValidateAsync(
        IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length > MessageConstants.MaxAttachmentSizeBytes)
        {
            throw new AttachmentTooLargeException();
        }

        var fileName = SanitizeFileName(file.FileName);
        var extension = Path.GetExtension(fileName);
        if (ExecutableExtensions.Contains(extension))
        {
            throw new UnsupportedAttachmentTypeException();
        }

        if (file.Length == 0)
        {
            return new ValidatedAttachment(fileName, 0, "application/octet-stream");
        }

        var header = new byte[(int)Math.Min(file.Length, 512)];
        await using var stream = file.OpenReadStream();
        var bytesRead = 0;
        while (bytesRead < header.Length)
        {
            var count = await stream.ReadAsync(header.AsMemory(bytesRead), cancellationToken);
            if (count == 0)
            {
                break;
            }

            bytesRead += count;
        }

        var contentType = DetectContentType(header.AsSpan(0, bytesRead));
        if (contentType is null)
        {
            throw new UnsupportedAttachmentTypeException();
        }

        return new ValidatedAttachment(fileName, file.Length, contentType);
    }

    private static string SanitizeFileName(string fileName)
    {
        var name = Path.GetFileName(fileName.Replace('\\', '/'));
        name = new string(name.Where(character => !char.IsControl(character)).ToArray()).Trim();
        if (string.IsNullOrWhiteSpace(name) ||
            name.Length > MessageConstants.AttachmentFileNameMaxLength)
        {
            throw new MessageValidationException(
                MessageConstants.Fields.File,
                MessageConstants.Messages.InvalidAttachmentName);
        }

        return name;
    }

    private static string? DetectContentType(ReadOnlySpan<byte> header)
    {
        if (StartsWith(header, [0x4D, 0x5A]) ||
            StartsWith(header, [0x7F, 0x45, 0x4C, 0x46]) ||
            StartsWith(header, [0x23, 0x21]) ||
            StartsWith(header, [0xFE, 0xED, 0xFA, 0xCE]) ||
            StartsWith(header, [0xFE, 0xED, 0xFA, 0xCF]) ||
            StartsWith(header, [0xCE, 0xFA, 0xED, 0xFE]) ||
            StartsWith(header, [0xCF, 0xFA, 0xED, 0xFE]) ||
            StartsWith(header, [0xCA, 0xFE, 0xBA, 0xBE]) ||
            StartsWith(header, [0xBE, 0xBA, 0xFE, 0xCA]) ||
            StartsWith(header, [0xCA, 0xFE, 0xBA, 0xBF]) ||
            StartsWith(header, [0xBF, 0xBA, 0xFE, 0xCA]))
        {
            return null;
        }

        if (StartsWith(header, [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
        {
            return "image/png";
        }

        if (StartsWith(header, [0xFF, 0xD8, 0xFF]))
        {
            return "image/jpeg";
        }

        if (StartsWith(header, "GIF87a"u8) || StartsWith(header, "GIF89a"u8))
        {
            return "image/gif";
        }

        if (header.Length >= 12 &&
            StartsWith(header, "RIFF"u8) &&
            header[8..].StartsWith("WEBP"u8))
        {
            return "image/webp";
        }

        if (StartsWith(header, "%PDF-"u8))
        {
            return "application/pdf";
        }

        if (header.Length >= 12 &&
            StartsWith(header, "RIFF"u8) &&
            header[8..].StartsWith("WAVE"u8))
        {
            return "audio/wav";
        }

        if (StartsWith(header, "ID3"u8) ||
            (header.Length >= 2 && header[0] == 0xFF && (header[1] & 0xE0) == 0xE0))
        {
            return "audio/mpeg";
        }

        if (header.Length >= 8 && header[4..].StartsWith("ftyp"u8))
        {
            return "video/mp4";
        }

        if (StartsWith(header, [0x50, 0x4B, 0x03, 0x04]) ||
            StartsWith(header, [0x50, 0x4B, 0x05, 0x06]) ||
            StartsWith(header, [0x50, 0x4B, 0x07, 0x08]))
        {
            return "application/zip";
        }

        if (StartsWith(header, [0x1F, 0x8B]))
        {
            return "application/gzip";
        }

        if (StartsWith(header, [0x37, 0x7A, 0xBC, 0xAF, 0x27, 0x1C]))
        {
            return "application/x-7z-compressed";
        }

        if (StartsWith(header, [0x52, 0x61, 0x72, 0x21, 0x1A, 0x07]))
        {
            return "application/vnd.rar";
        }

        if (StartsWith(header, [0x42, 0x4D]))
        {
            return "image/bmp";
        }

        if (StartsWith(header, [0x49, 0x49, 0x2A, 0x00]) ||
            StartsWith(header, [0x4D, 0x4D, 0x00, 0x2A]))
        {
            return "image/tiff";
        }

        return IsUtf8Text(header) ? "text/plain" : null;
    }

    private static bool IsUtf8Text(ReadOnlySpan<byte> data)
    {
        var offset = 0;
        while (offset < data.Length)
        {
            var status = Rune.DecodeFromUtf8(data[offset..], out var rune, out var consumed);
            if (status == System.Buffers.OperationStatus.NeedMoreData)
            {
                return true;
            }

            if (status != System.Buffers.OperationStatus.Done ||
                (Rune.IsControl(rune) && rune.Value is not ('\t' or '\n' or '\r' or '\f')))
            {
                return false;
            }

            offset += consumed;
        }

        return true;
    }

    private static bool StartsWith(ReadOnlySpan<byte> value, ReadOnlySpan<byte> prefix) =>
        value.StartsWith(prefix);
}
