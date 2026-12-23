using System.Globalization;
using Microsoft.Extensions.Options;
using VillaHub.Web.Configuration;
using VillaHub.Web.Models.Api;

namespace VillaHub.Web.Services;

public class BookingService : BaseService
{
    public BookingService(
        IHttpClientFactory httpClientFactory,
        IHttpContextAccessor httpContextAccessor,
        IOptions<ApiSettings> apiSettings)
        : base(httpClientFactory, httpContextAccessor, apiSettings)
    {
    }

    public Task<ApiResponse<BookingDto>> CreateAsync(CreateBookingRequest request, CancellationToken cancellationToken = default) =>
        PostAsync<BookingDto>("/api/bookings", request, cancellationToken);

    public Task<ApiResponse<PagedResult<BookingDto>>> GetMyAsync(string? status, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var url = BuildQuery(
            "/api/bookings/my",
            ("status", status),
            ("page", page.ToString(CultureInfo.InvariantCulture)),
            ("pageSize", pageSize.ToString(CultureInfo.InvariantCulture)));

        return GetAsync<PagedResult<BookingDto>>(url, cancellationToken);
    }

    public Task<ApiResponse<PagedResult<BookingDto>>> GetOwnerAsync(string? status, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var url = BuildQuery(
            "/api/bookings/owner",
            ("status", status),
            ("page", page.ToString(CultureInfo.InvariantCulture)),
            ("pageSize", pageSize.ToString(CultureInfo.InvariantCulture)));

        return GetAsync<PagedResult<BookingDto>>(url, cancellationToken);
    }

    public Task<ApiResponse<BookingDto>> ConfirmAsync(Guid id, CancellationToken cancellationToken = default) =>
        PostAsync<BookingDto>($"/api/bookings/{id}/confirm", null, cancellationToken);

    public Task<ApiResponse<BookingDto>> RejectAsync(Guid id, CancellationToken cancellationToken = default) =>
        PostAsync<BookingDto>($"/api/bookings/{id}/reject", null, cancellationToken);

    public Task<ApiResponse<BookingDto>> CancelAsync(Guid id, CancellationToken cancellationToken = default) =>
        PostAsync<BookingDto>($"/api/bookings/{id}/cancel", null, cancellationToken);
}
