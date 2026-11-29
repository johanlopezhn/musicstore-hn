namespace MusicStore.Application.Common.Interfaces;

public interface IFileStorage
{
    Task<string> SaveAvatarAsync(int usuarioId, Stream content, string originalFileName, CancellationToken cancellationToken = default);
    Task<string> SaveMediaAsync(Stream content, string originalFileName, CancellationToken cancellationToken = default);
    Task<string> SaveThumbnailAsync(Stream content, string originalFileName, CancellationToken cancellationToken = default);
    string GetPath(string fileName);
    bool Exists(string fileName);
    void Delete(string fileName);
}
