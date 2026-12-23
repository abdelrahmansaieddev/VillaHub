namespace VillaHub.Web.Models.Api;

public class VillaReviewsDto
{
    public Guid VillaId { get; set; }
    public double? AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
    public List<ReviewDto> Items { get; set; } = new();
}

public class ReviewDto
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public Guid VillaId { get; set; }
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
}
