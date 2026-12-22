using VillaHub.Application.DTOs.Reviews;
using VillaHub.Domain.Entities;

namespace VillaHub.Application.Mappings;

public static class ReviewMapping
{
    public static ReviewDto ToDto(this Review review) => new()
    {
        Id = review.Id,
        BookingId = review.BookingId,
        VillaId = review.VillaId,
        CustomerId = review.CustomerId,
        CustomerName = review.Customer?.FullName ?? string.Empty,
        Rating = review.Rating,
        Comment = review.Comment,
        CreatedAt = review.CreatedAt
    };
}
