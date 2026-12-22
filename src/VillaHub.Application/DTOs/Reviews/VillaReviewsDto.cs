namespace VillaHub.Application.DTOs.Reviews;

public class VillaReviewsDto
{
    public Guid VillaId { get; set; }
    public double? AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
    public IReadOnlyList<ReviewDto> Items { get; set; } = Array.Empty<ReviewDto>();
}
