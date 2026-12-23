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

    public async Task<IActionResult> Details(
        Guid id,
        int reviewPage = 1,
        DateTime? checkIn = null,
        DateTime? checkOut = null,
        CancellationToken cancellationToken = default)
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

        var today = DateTime.UtcNow.Date;
        var resolvedCheckIn = checkIn.HasValue && checkIn.Value.Date >= today ? checkIn.Value.Date : today.AddDays(1);
        var resolvedCheckOut = checkOut.HasValue && checkOut.Value.Date > resolvedCheckIn
            ? checkOut.Value.Date
            : resolvedCheckIn.AddDays(2);

        var model = new VillaDetailsViewModel
        {
            Villa = villaResponse.Data,
            Reviews = reviewsResponse.Data ?? new VillaReviewsDto { VillaId = id, Page = reviewPage, PageSize = 5 },
            Booking = new CreateBookingViewModel
            {
                VillaId = id,
                CheckIn = resolvedCheckIn,
                CheckOut = resolvedCheckOut,
                GuestCount = 1
            }
        };

        return View(model);
    }
}
