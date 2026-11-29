using MusicStore.Application.Common.Interfaces;

namespace MusicStore.Infrastructure.Storage;

public class LocalFileStorage : IFileStorage
{
    private readonly string _root;

    public LocalFileStorage(StorageOptions options)
    {
        _root = Path.GetFullPath(options.Root, Directory.GetCurrentDirectory());
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveAvatarAsync(int usuarioId, Stream content, string originalFileName, CancellationToken cancellationToken = default)
    {
        var extension = NormalizeExtension(originalFileName, ".jpg");
        var fileName = $"avatar-{usuarioId}-{Guid.NewGuid():N}{extension}";
        await WriteAsync(fileName, content, cancellationToken);
        return fileName;
    }

    public async Task<string> SaveMediaAsync(Stream content, string originalFileName, CancellationToken cancellationToken = default)
    {
        var extension = NormalizeExtension(originalFileName, ".bin");
        var fileName = $"{Guid.NewGuid():N}{extension}";
        await WriteAsync(fileName, content, cancellationToken);
        return fileName;
    }

    public async Task<string> SaveThumbnailAsync(Stream content, string originalFileName, CancellationToken cancellationToken = default)
    {
        var extension = NormalizeExtension(originalFileName, ".jpg");
        var fileName = $"thumb-{Guid.NewGuid():N}{extension}";
        await WriteAsync(fileName, content, cancellationToken);
        return fileName;
    }

    public string GetPath(string fileName) => Path.Combine(_root, Path.GetFileName(fileName));

    public bool Exists(string fileName) => File.Exists(GetPath(fileName));

    public void Delete(string fileName)
    {
        try
        {
            var path = GetPath(fileName);
            if (File.Exists(path)) File.Delete(path);
        }
        catch (IOException)
        {
            // Un archivo en uso se puede limpiar después; no debe romper la petición.
        }
    }

    private async Task WriteAsync(string fileName, Stream content, CancellationToken cancellationToken)
    {
        var path = GetPath(fileName);
        await using var stream = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true);

        await content.CopyToAsync(stream, cancellationToken);
    }

    private static string NormalizeExtension(string? fileName, string fallback)
    {
        var extension = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(extension) || extension.Length > 10 || extension.Contains('/') || extension.Contains('\\'))
            return fallback;
        return extension;
    }
}
