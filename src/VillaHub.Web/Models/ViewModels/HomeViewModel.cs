using VillaHub.Web.Models.Api;

namespace VillaHub.Web.Models.ViewModels;

public class HomeViewModel
{
    public VillaSearchQuery Filters { get; set; } = new();
    public PagedResult<VillaDto> Result { get; set; } = new();
}
