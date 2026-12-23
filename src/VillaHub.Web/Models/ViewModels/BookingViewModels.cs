using VillaHub.Web.Models.Api;

namespace VillaHub.Web.Models.ViewModels;

public class BookingListViewModel
{
    public PagedResult<BookingDto> Result { get; set; } = new();
    public string? Status { get; set; }
    public bool IsOwnerView { get; set; }
    public int Page { get; set; } = 1;
}
