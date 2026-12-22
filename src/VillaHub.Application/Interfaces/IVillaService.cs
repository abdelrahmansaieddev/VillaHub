using VillaHub.Application.Common;
using VillaHub.Application.DTOs.Villas;

namespace VillaHub.Application.Interfaces;

public interface IVillaService
{
    Task<Result<PagedResult<VillaDto>>> SearchAsync(VillaSearchQuery query, CancellationToken cancellationToken = default);
    Task<Result<VillaDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<VillaDto>> CreateAsync(Guid userId, string role, CreateVillaRequest request, CancellationToken cancellationToken = default);
    Task<Result<VillaDto>> UpdateAsync(Guid id, Guid userId, string role, UpdateVillaRequest request, CancellationToken cancellationToken = default);
    Task<Result<string>> DeleteAsync(Guid id, Guid userId, string role, CancellationToken cancellationToken = default);
    Task<Result<VillaImageDto>> UploadImageAsync(Guid id, Guid userId, string role, Stream content, string fileName, string? contentType, long length, CancellationToken cancellationToken = default);
    Task<Result<string>> DeleteImageAsync(Guid id, Guid imageId, Guid userId, string role, CancellationToken cancellationToken = default);
    Task<Result<VillaImageDto>> SetMainImageAsync(Guid id, Guid imageId, Guid userId, string role, CancellationToken cancellationToken = default);
}
