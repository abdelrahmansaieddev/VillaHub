using Microsoft.Extensions.Options;
using VillaHub.Application.Common.Settings;
using VillaHub.Application.Interfaces;

namespace VillaHub.Infrastructure.Storage;

public class LocalFileStorage : IFileStorage
{
    private readonly FileStorageSettings _settings;

    public LocalFileStorage(IOptions<FileStorageSettings> options)
    {
        _settings = options.Value;
    }

    public async Task<string> SaveAsync(Stream content, string extension, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_settings.RootPath))
        {
            throw new InvalidOperationException("File storage root path is not configured.");
        }

        Directory.CreateDirectory(_settings.RootPath);
        var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var fullPath = Path.Combine(_settings.RootPath, fileName);

        await using (var fileStream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
        {
            await content.CopyToAsync(fileStream, cancellationToken);
        }

        var requestPath = string.IsNullOrWhiteSpace(_settings.RequestPath)
            ? "/uploads/villas"
            : _settings.RequestPath.TrimEnd('/');

        return $"{requestPath}/{fileName}";
    }

    public Task DeleteAsync(string fileUrl, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(fileUrl) || string.IsNullOrWhiteSpace(_settings.RootPath))
        {
            return Task.CompletedTask;
        }

        var fileName = Path.GetFileName(fileUrl);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return Task.CompletedTask;
        }

        var fullPath = Path.Combine(_settings.RootPath, fileName);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }
}
