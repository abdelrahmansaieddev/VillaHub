using Microsoft.AspNetCore.Mvc;
using VillaHub.Web.Models.Api;
using VillaHub.Web.Models.ViewModels;
using VillaHub.Web.Services;

namespace VillaHub.Web.Controllers;

public class VillasController : WebControllerBase
{
    private readonly VillaService _villas;

    public VillasController(VillaService villas)
    {
        _villas = villas;
    }

    public async Task<IActionResult> Details(Guid id, int reviewPage = 1, CancellationToken cancellationToken = default)
    {
        reviewPage = reviewPage < 1 ? 1 : reviewPage;

        var villaResponse = await _villas.GetByIdAsync(id, cancellationToken);
        if (!villaResponse.Success || villaResponse.Data is null)
        {
            TempData["Error"] = ErrorText(villaResponse);
            return RedirectToAction("Index", "Home");
        }

        var reviewsResponse = await _villas.GetReviewsAsync(id, reviewPage, 5, cancellationToken);
        if (!reviewsResponse.Success)
        {
            TempData["Error"] = ErrorText(reviewsResponse);
        }

        var model = new VillaDetailsViewModel
        {
            Villa = villaResponse.Data,
            Reviews = reviewsResponse.Data ?? new VillaReviewsDto { VillaId = id, Page = reviewPage, PageSize = 5 },
            Booking = new CreateBookingViewModel
            {
                VillaId = id,
                CheckIn = DateTime.UtcNow.Date.AddDays(1),
                CheckOut = DateTime.UtcNow.Date.AddDays(3),
                GuestCount = 1
            }
        };

        return View(model);
    }
}
