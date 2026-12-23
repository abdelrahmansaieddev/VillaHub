using System.Globalization;
using Microsoft.Extensions.Options;
using VillaHub.Web.Configuration;
using VillaHub.Web.Models.Api;

namespace VillaHub.Web.Services;

public class VillaService : BaseService
{
    public VillaService(
        IHttpClientFactory httpClientFactory,
        IHttpContextAccessor httpContextAccessor,
        IOptions<ApiSettings> apiSettings)
        : base(httpClientFactory, httpContextAccessor, apiSettings)
    {
    }

    public Task<ApiResponse<PagedResult<VillaDto>>> SearchAsync(VillaSearchQuery query, CancellationToken cancellationToken = default)
    {
        var url = BuildQuery(
            "/api/villas",
            ("city", query.City),
            ("minPrice", query.MinPrice?.ToString(CultureInfo.InvariantCulture)),
            ("maxPrice", query.MaxPrice?.ToString(CultureInfo.InvariantCulture)),
            ("guests", query.Guests?.ToString(CultureInfo.InvariantCulture)),
            ("sortBy", query.SortBy),
            ("sortDirection", query.SortDirection),
            ("page", query.Page.ToString(CultureInfo.InvariantCulture)),
            ("pageSize", query.PageSize.ToString(CultureInfo.InvariantCulture)));

        return GetAsync<PagedResult<VillaDto>>(url, cancellationToken);
    }

    public Task<ApiResponse<VillaDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetAsync<VillaDto>($"/api/villas/{id}", cancellationToken);

    public Task<ApiResponse<List<AmenityDto>>> GetAmenitiesAsync(CancellationToken cancellationToken = default) =>
        GetAsync<List<AmenityDto>>("/api/amenities", cancellationToken);

    public Task<ApiResponse<VillaReviewsDto>> GetReviewsAsync(Guid villaId, int page = 1, int pageSize = 5, CancellationToken cancellationToken = default)
    {
        var url = BuildQuery(
            $"/api/villas/{villaId}/reviews",
            ("page", page.ToString(CultureInfo.InvariantCulture)),
            ("pageSize", pageSize.ToString(CultureInfo.InvariantCulture)));

        return GetAsync<VillaReviewsDto>(url, cancellationToken);
    }

    public Task<ApiResponse<VillaDto>> CreateVillaAsync(CreateVillaRequest request, CancellationToken cancellationToken = default) =>
        PostAsync<VillaDto>("/api/villas", request, cancellationToken);

    public Task<ApiResponse<VillaDto>> UpdateVillaAsync(Guid id, UpdateVillaRequest request, CancellationToken cancellationToken = default) =>
        PutAsync<VillaDto>($"/api/villas/{id}", request, cancellationToken);

    public async Task<ApiResponse<List<VillaDto>>> GetOwnerVillasAsync(Guid ownerId, CancellationToken cancellationToken = default)
    {
        var ownerVillas = new List<VillaDto>();
        var page = 1;

        while (true)
        {
            var response = await SearchAsync(new VillaSearchQuery
            {
                Page = page,
                PageSize = 50,
                SortBy = "createdAt",
                SortDirection = "desc"
            }, cancellationToken);

            if (!response.Success || response.Data is null)
            {
                return Failure<List<VillaDto>>(response.Message ?? "Could not load your villas.", response.Errors);
            }

            ownerVillas.AddRange(response.Data.Items.Where(v => v.OwnerId == ownerId));
            if (page >= response.Data.TotalPages || response.Data.TotalPages == 0)
            {
                break;
            }

            page++;
        }

        return new ApiResponse<List<VillaDto>> { Success = true, Data = ownerVillas };
    }
}
