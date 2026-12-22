using FluentValidation;
using VillaHub.Application.Common;
using VillaHub.Application.DTOs.Villas;
using VillaHub.Application.Interfaces;
using VillaHub.Application.Mappings;
using VillaHub.Domain.Entities;

namespace VillaHub.Application.Services;

public class VillaService : IVillaService
{
    private const long MaxImageSizeBytes = 5 * 1024 * 1024;
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };
    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/jpg", "image/png", "image/webp"
    };

    private readonly IVillaRepository _villas;
    private readonly IReviewRepository _reviews;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IFileStorage _fileStorage;
    private readonly IValidator<CreateVillaRequest> _createValidator;
    private readonly IValidator<UpdateVillaRequest> _updateValidator;
    private readonly IValidator<VillaSearchQuery> _searchValidator;

    public VillaService(
        IVillaRepository villas,
        IReviewRepository reviews,
        IUnitOfWork unitOfWork,
        IFileStorage fileStorage,
        IValidator<CreateVillaRequest> createValidator,
        IValidator<UpdateVillaRequest> updateValidator,
        IValidator<VillaSearchQuery> searchValidator)
    {
        _villas = villas;
        _reviews = reviews;
        _unitOfWork = unitOfWork;
        _fileStorage = fileStorage;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _searchValidator = searchValidator;
    }

    public async Task<Result<PagedResult<VillaDto>>> SearchAsync(VillaSearchQuery query, CancellationToken cancellationToken = default)
    {
        var validation = await _searchValidator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<PagedResult<VillaDto>>.Validation(validation.Errors.Select(e => e.ErrorMessage));
        }

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize > 50 ? 50 : query.PageSize;

        var (items, totalCount) = await _villas.SearchAsync(new VillaSearchQueryData
        {
            City = string.IsNullOrWhiteSpace(query.City) ? null : query.City.Trim(),
            MinPrice = query.MinPrice,
            MaxPrice = query.MaxPrice,
            Guests = query.Guests,
            SortBy = query.SortBy,
            SortDirection = query.SortDirection,
            Page = page,
            PageSize = pageSize
        }, cancellationToken);

        var dtos = items.Select(v => v.ToDto()).ToList();
        await ApplyRatingSummariesAsync(dtos, cancellationToken);

        return Result<PagedResult<VillaDto>>.Success(new PagedResult<VillaDto>
        {
            Items = dtos,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize)
        });
    }

    public async Task<Result<VillaDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var villa = await _villas.GetByIdAsync(id, includeInactive: false, cancellationToken);
        if (villa is null)
        {
            return Result<VillaDto>.Failure(ResultStatus.NotFound, "Villa not found.");
        }

        var dto = villa.ToDto();
        await ApplyRatingSummariesAsync(new[] { dto }, cancellationToken);
        return Result<VillaDto>.Success(dto);
    }

    public async Task<Result<VillaDto>> CreateAsync(Guid userId, string role, CreateVillaRequest request, CancellationToken cancellationToken = default)
    {
        if (!IsOwner(role) && !IsAdmin(role))
        {
            return Result<VillaDto>.Failure(ResultStatus.Forbidden, "Only Owners and Admins can create villas.");
        }

        var validation = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<VillaDto>.Validation(validation.Errors.Select(e => e.ErrorMessage));
        }

        var amenityIds = request.AmenityIds?.Distinct().ToList() ?? new List<Guid>();
        if (amenityIds.Count > 0 && !await _villas.AllAmenitiesExistAsync(amenityIds, cancellationToken))
        {
            return Result<VillaDto>.Validation(new[] { "One or more amenity ids are invalid." });
        }

        var villa = new Villa
        {
            OwnerId = userId,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Address = request.Address.Trim(),
            City = request.City.Trim(),
            PricePerNight = request.PricePerNight,
            Bedrooms = request.Bedrooms,
            Bathrooms = request.Bathrooms,
            MaxGuests = request.MaxGuests,
            IsActive = true
        };

        foreach (var amenityId in amenityIds)
        {
            villa.VillaAmenities.Add(new VillaAmenity { VillaId = villa.Id, AmenityId = amenityId });
        }

        await _villas.AddAsync(villa, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var created = await _villas.GetByIdAsync(villa.Id, includeInactive: true, cancellationToken);
        var createdDto = created!.ToDto();
        await ApplyRatingSummariesAsync(new[] { createdDto }, cancellationToken);
        return Result<VillaDto>.Success(createdDto, "Villa created successfully.");
    }

    public async Task<Result<VillaDto>> UpdateAsync(Guid id, Guid userId, string role, UpdateVillaRequest request, CancellationToken cancellationToken = default)
    {
        if (!IsOwner(role) && !IsAdmin(role))
        {
            return Result<VillaDto>.Failure(ResultStatus.Forbidden, "Only Owners and Admins can update villas.");
        }

        var validation = await _updateValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<VillaDto>.Validation(validation.Errors.Select(e => e.ErrorMessage));
        }

        var villa = await _villas.GetForUpdateAsync(id, cancellationToken);
        var accessError = CheckManageAccess<VillaDto>(villa, userId, role);
        if (accessError is not null)
        {
            return accessError;
        }

        List<Guid>? amenityIds = null;
        if (request.AmenityIds is not null)
        {
            amenityIds = request.AmenityIds.Distinct().ToList();
            if (amenityIds.Count > 0 && !await _villas.AllAmenitiesExistAsync(amenityIds, cancellationToken))
            {
                return Result<VillaDto>.Validation(new[] { "One or more amenity ids are invalid." });
            }
        }

        villa!.Title = request.Title.Trim();
        villa.Description = request.Description.Trim();
        villa.Address = request.Address.Trim();
        villa.City = request.City.Trim();
        villa.PricePerNight = request.PricePerNight;
        villa.Bedrooms = request.Bedrooms;
        villa.Bathrooms = request.Bathrooms;
        villa.MaxGuests = request.MaxGuests;

        if (amenityIds is not null)
        {
            villa.VillaAmenities.Clear();
            foreach (var amenityId in amenityIds)
            {
                _villas.AddVillaAmenity(new VillaAmenity { VillaId = villa.Id, AmenityId = amenityId });
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var updated = await _villas.GetByIdAsync(villa.Id, includeInactive: true, cancellationToken);
        var updatedDto = updated!.ToDto();
        await ApplyRatingSummariesAsync(new[] { updatedDto }, cancellationToken);
        return Result<VillaDto>.Success(updatedDto, "Villa updated successfully.");
    }

    public async Task<Result<string>> DeleteAsync(Guid id, Guid userId, string role, CancellationToken cancellationToken = default)
    {
        if (!IsOwner(role) && !IsAdmin(role))
        {
            return Result<string>.Failure(ResultStatus.Forbidden, "Only Owners and Admins can delete villas.");
        }

        var villa = await _villas.GetForUpdateAsync(id, cancellationToken);
        var accessError = CheckManageAccess<string>(villa, userId, role);
        if (accessError is not null)
        {
            return accessError;
        }

        villa!.IsActive = false;
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<string>.Success("Villa deleted successfully.", "Villa soft-deleted.");
    }

    public async Task<Result<VillaImageDto>> UploadImageAsync(
        Guid id,
        Guid userId,
        string role,
        Stream content,
        string fileName,
        string? contentType,
        long length,
        CancellationToken cancellationToken = default)
    {
        if (!IsOwner(role) && !IsAdmin(role))
        {
            return Result<VillaImageDto>.Failure(ResultStatus.Forbidden, "Only Owners and Admins can upload villa images.");
        }

        var fileError = ValidateImage(fileName, contentType, length);
        if (fileError is not null)
        {
            return Result<VillaImageDto>.Validation(new[] { fileError });
        }

        var villa = await _villas.GetForUpdateAsync(id, cancellationToken);
        var accessError = CheckManageAccess<VillaImageDto>(villa, userId, role);
        if (accessError is not null)
        {
            return accessError;
        }

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        var imageUrl = await _fileStorage.SaveAsync(content, extension, cancellationToken);

        var image = new VillaImage
        {
            VillaId = villa!.Id,
            ImageUrl = imageUrl,
            IsCover = villa.Images.Count == 0,
            SortOrder = villa.Images.Count == 0 ? 0 : villa.Images.Max(i => i.SortOrder) + 1
        };

        await _villas.AddImageAsync(image, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<VillaImageDto>.Success(image.ToDto(), "Image uploaded successfully.");
    }

    public async Task<Result<string>> DeleteImageAsync(Guid id, Guid imageId, Guid userId, string role, CancellationToken cancellationToken = default)
    {
        if (!IsOwner(role) && !IsAdmin(role))
        {
            return Result<string>.Failure(ResultStatus.Forbidden, "Only Owners and Admins can delete villa images.");
        }

        var villa = await _villas.GetForUpdateAsync(id, cancellationToken);
        var accessError = CheckManageAccess<string>(villa, userId, role);
        if (accessError is not null)
        {
            return accessError;
        }

        var image = villa!.Images.FirstOrDefault(i => i.Id == imageId);
        if (image is null)
        {
            return Result<string>.Failure(ResultStatus.NotFound, "Image not found.");
        }

        var wasCover = image.IsCover;
        var imageUrl = image.ImageUrl;
        villa.Images.Remove(image);
        _villas.RemoveImage(image);

        if (wasCover && villa.Images.Count > 0)
        {
            var next = villa.Images.OrderBy(i => i.SortOrder).ThenBy(i => i.CreatedAt).First();
            next.IsCover = true;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _fileStorage.DeleteAsync(imageUrl, cancellationToken);

        return Result<string>.Success("Image deleted successfully.", "Image deleted.");
    }

    public async Task<Result<VillaImageDto>> SetMainImageAsync(Guid id, Guid imageId, Guid userId, string role, CancellationToken cancellationToken = default)
    {
        if (!IsOwner(role) && !IsAdmin(role))
        {
            return Result<VillaImageDto>.Failure(ResultStatus.Forbidden, "Only Owners and Admins can change the main image.");
        }

        var villa = await _villas.GetForUpdateAsync(id, cancellationToken);
        var accessError = CheckManageAccess<VillaImageDto>(villa, userId, role);
        if (accessError is not null)
        {
            return accessError;
        }

        var image = villa!.Images.FirstOrDefault(i => i.Id == imageId);
        if (image is null)
        {
            return Result<VillaImageDto>.Failure(ResultStatus.NotFound, "Image not found.");
        }

        foreach (var villaImage in villa.Images)
        {
            villaImage.IsCover = villaImage.Id == imageId;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<VillaImageDto>.Success(image.ToDto(), "Main image updated successfully.");
    }

    private async Task ApplyRatingSummariesAsync(IReadOnlyCollection<VillaDto> villas, CancellationToken cancellationToken)
    {
        if (villas.Count == 0)
        {
            return;
        }

        var summaries = await _reviews.GetVillaRatingSummariesAsync(villas.Select(v => v.Id).ToList(), cancellationToken);
        foreach (var villa in villas)
        {
            if (summaries.TryGetValue(villa.Id, out var summary))
            {
                villa.AverageRating = summary.AverageRating;
                villa.ReviewCount = summary.ReviewCount;
            }
        }
    }

    private static Result<T>? CheckManageAccess<T>(Villa? villa, Guid userId, string role)
    {
        if (villa is null)
        {
            return Result<T>.Failure(ResultStatus.NotFound, "Villa not found.");
        }

        if (IsAdmin(role))
        {
            return null;
        }

        if (!IsOwner(role) || villa.OwnerId != userId)
        {
            return Result<T>.Failure(ResultStatus.Forbidden, "You do not have permission to manage this villa.");
        }

        return null;
    }

    private static string? ValidateImage(string fileName, string? contentType, long length)
    {
        if (length <= 0)
        {
            return "Image file is required.";
        }

        if (length > MaxImageSizeBytes)
        {
            return "Image size must not exceed 5 MB.";
        }

        var extension = Path.GetExtension(fileName);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
        {
            return "Only jpg, png, and webp images are allowed.";
        }

        if (!string.IsNullOrWhiteSpace(contentType) && !AllowedContentTypes.Contains(contentType))
        {
            return "Only jpg, png, and webp images are allowed.";
        }

        return null;
    }

    private static bool IsAdmin(string role) => role.Equals("Admin", StringComparison.OrdinalIgnoreCase);
    private static bool IsOwner(string role) => role.Equals("Owner", StringComparison.OrdinalIgnoreCase);
}
