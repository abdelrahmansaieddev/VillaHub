using FluentValidation;
using VillaHub.Application.Common;
using VillaHub.Application.DTOs.Reviews;
using VillaHub.Application.Interfaces;
using VillaHub.Application.Mappings;
using VillaHub.Domain.Entities;
using VillaHub.Domain.Enums;

namespace VillaHub.Application.Services;

public class ReviewService : IReviewService
{
    private readonly IReviewRepository _reviews;
    private readonly IBookingRepository _bookings;
    private readonly IVillaRepository _villas;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CreateReviewRequest> _createValidator;
    private readonly IValidator<ReviewQuery> _queryValidator;

    public ReviewService(
        IReviewRepository reviews,
        IBookingRepository bookings,
        IVillaRepository villas,
        IUnitOfWork unitOfWork,
        IValidator<CreateReviewRequest> createValidator,
        IValidator<ReviewQuery> queryValidator)
    {
        _reviews = reviews;
        _bookings = bookings;
        _villas = villas;
        _unitOfWork = unitOfWork;
        _createValidator = createValidator;
        _queryValidator = queryValidator;
    }

    public async Task<Result<ReviewDto>> CreateAsync(
        Guid userId,
        string role,
        CreateReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!IsCustomer(role))
        {
            return Result<ReviewDto>.Failure(ResultStatus.Forbidden, "Only Customers can write reviews.");
        }

        var validation = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<ReviewDto>.Validation(validation.Errors.Select(e => e.ErrorMessage));
        }

        var booking = await _bookings.GetDetailAsync(request.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result<ReviewDto>.Failure(ResultStatus.NotFound, "Booking not found.");
        }

        if (booking.CustomerId != userId)
        {
            return Result<ReviewDto>.Failure(ResultStatus.Forbidden, "You can only review your own bookings.");
        }

        if (!IsCompletedForReview(booking))
        {
            return Result<ReviewDto>.Failure(ResultStatus.ValidationError, "Only completed bookings can be reviewed.");
        }

        if (await _reviews.ExistsForBookingAsync(booking.Id, cancellationToken))
        {
            return Result<ReviewDto>.Failure(ResultStatus.Conflict, "This booking has already been reviewed.");
        }

        var review = new Review
        {
            BookingId = booking.Id,
            VillaId = booking.VillaId,
            CustomerId = userId,
            Rating = request.Rating,
            Comment = request.Comment.Trim()
        };

        await _reviews.AddAsync(review, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var created = await _reviews.GetByIdAsync(review.Id, cancellationToken);
        return Result<ReviewDto>.Success(created!.ToDto(), "Review created successfully.");
    }

    public async Task<Result<VillaReviewsDto>> GetByVillaAsync(
        Guid villaId,
        ReviewQuery query,
        CancellationToken cancellationToken = default)
    {
        var validation = await _queryValidator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<VillaReviewsDto>.Validation(validation.Errors.Select(e => e.ErrorMessage));
        }

        var villa = await _villas.GetByIdAsync(villaId, includeInactive: false, cancellationToken);
        if (villa is null)
        {
            return Result<VillaReviewsDto>.Failure(ResultStatus.NotFound, "Villa not found.");
        }

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize > 50 ? 50 : query.PageSize;
        var (items, totalCount) = await _reviews.GetByVillaAsync(villaId, page, pageSize, cancellationToken);

        var summaries = await _reviews.GetVillaRatingSummariesAsync(new[] { villaId }, cancellationToken);
        summaries.TryGetValue(villaId, out var summary);

        return Result<VillaReviewsDto>.Success(new VillaReviewsDto
        {
            VillaId = villaId,
            AverageRating = summary?.AverageRating,
            ReviewCount = totalCount,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize),
            Items = items.Select(r => r.ToDto()).ToList()
        });
    }

    private static bool IsCompletedForReview(Booking booking) =>
        booking.Status == BookingStatus.Completed ||
        (booking.Status == BookingStatus.Confirmed && booking.CheckOut <= DateTime.UtcNow);

    private static bool IsCustomer(string role) => role.Equals("Customer", StringComparison.OrdinalIgnoreCase);
}
