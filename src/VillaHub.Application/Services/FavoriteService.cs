using FluentValidation;
using VillaHub.Application.Common;
using VillaHub.Application.DTOs.Favorites;
using VillaHub.Application.Interfaces;
using VillaHub.Application.Mappings;
using VillaHub.Domain.Entities;

namespace VillaHub.Application.Services;

public class FavoriteService : IFavoriteService
{
    private readonly IFavoriteRepository _favorites;
    private readonly IVillaRepository _villas;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<FavoriteQuery> _queryValidator;

    public FavoriteService(
        IFavoriteRepository favorites,
        IVillaRepository villas,
        IUnitOfWork unitOfWork,
        IValidator<FavoriteQuery> queryValidator)
    {
        _favorites = favorites;
        _villas = villas;
        _unitOfWork = unitOfWork;
        _queryValidator = queryValidator;
    }

    public async Task<Result<AddFavoriteResult>> AddAsync(
        Guid userId,
        string role,
        Guid villaId,
        CancellationToken cancellationToken = default)
    {
        if (!IsCustomer(role))
        {
            return Result<AddFavoriteResult>.Failure(ResultStatus.Forbidden, "Only Customers can manage favorites.");
        }

        var villa = await _villas.GetByIdAsync(villaId, includeInactive: false, cancellationToken);
        if (villa is null)
        {
            return Result<AddFavoriteResult>.Failure(ResultStatus.NotFound, "Villa not found.");
        }

        var existing = await _favorites.GetByUserAndVillaAsync(userId, villaId, cancellationToken);
        if (existing is not null)
        {
            return Result<AddFavoriteResult>.Success(new AddFavoriteResult
            {
                Favorite = existing.ToDto(),
                AlreadyExists = true
            }, "Villa is already in favorites.");
        }

        var favorite = new Favorite
        {
            UserId = userId,
            VillaId = villaId
        };

        await _favorites.AddAsync(favorite, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var created = await _favorites.GetByUserAndVillaAsync(userId, villaId, cancellationToken);
        return Result<AddFavoriteResult>.Success(new AddFavoriteResult
        {
            Favorite = created!.ToDto(),
            AlreadyExists = false
        }, "Villa added to favorites.");
    }

    public async Task<Result<string>> RemoveAsync(
        Guid userId,
        string role,
        Guid villaId,
        CancellationToken cancellationToken = default)
    {
        if (!IsCustomer(role))
        {
            return Result<string>.Failure(ResultStatus.Forbidden, "Only Customers can manage favorites.");
        }

        var favorite = await _favorites.GetByUserAndVillaAsync(userId, villaId, cancellationToken);
        if (favorite is null)
        {
            return Result<string>.Failure(ResultStatus.NotFound, "Favorite not found.");
        }

        _favorites.Remove(favorite);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<string>.Success("Favorite removed.", "Favorite removed successfully.");
    }

    public async Task<Result<PagedResult<FavoriteDto>>> GetMyAsync(
        Guid userId,
        string role,
        FavoriteQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!IsCustomer(role))
        {
            return Result<PagedResult<FavoriteDto>>.Failure(ResultStatus.Forbidden, "Only Customers can view favorites.");
        }

        var validation = await _queryValidator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<PagedResult<FavoriteDto>>.Validation(validation.Errors.Select(e => e.ErrorMessage));
        }

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize > 50 ? 50 : query.PageSize;
        var (items, totalCount) = await _favorites.GetByUserAsync(userId, page, pageSize, cancellationToken);

        return Result<PagedResult<FavoriteDto>>.Success(new PagedResult<FavoriteDto>
        {
            Items = items.Select(f => f.ToDto()).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize)
        });
    }

    private static bool IsCustomer(string role) => role.Equals("Customer", StringComparison.OrdinalIgnoreCase);
}
