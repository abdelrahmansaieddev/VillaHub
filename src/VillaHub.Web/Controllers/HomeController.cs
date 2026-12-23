using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VillaHub.Web.Models;
using VillaHub.Web.Models.Api;
using VillaHub.Web.Models.ViewModels;
using VillaHub.Web.Services;

namespace VillaHub.Web.Controllers;

public class HomeController : WebControllerBase
{
    private readonly VillaService _villas;

    public HomeController(VillaService villas)
    {
        _villas = villas;
    }

    public async Task<IActionResult> Index([FromQuery] VillaSearchQuery query, CancellationToken cancellationToken)
    {
        query.SortBy = string.IsNullOrWhiteSpace(query.SortBy) ? "createdAt" : query.SortBy;
        query.SortDirection = string.IsNullOrWhiteSpace(query.SortDirection) ? "desc" : query.SortDirection;
        query.Page = query.Page < 1 ? 1 : query.Page;
        query.PageSize = query.PageSize is < 1 or > 50 ? 9 : query.PageSize;

        var response = await _villas.SearchAsync(query, cancellationToken);
        if (!response.Success || response.Data is null)
        {
            AddApiErrors(response);
            TempData["Error"] = ErrorText(response);
        }

        var model = new HomeViewModel
        {
            Filters = query,
            Result = response.Data ?? new PagedResult<VillaDto>()
        };

        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
