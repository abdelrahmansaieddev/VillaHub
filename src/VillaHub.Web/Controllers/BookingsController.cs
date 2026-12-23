using Microsoft.AspNetCore.Mvc;
using VillaHub.Web.Helpers;
using VillaHub.Web.Models.Api;
using VillaHub.Web.Models.ViewModels;
using VillaHub.Web.Services;

namespace VillaHub.Web.Controllers;

public class BookingsController : WebControllerBase
{
    private readonly BookingService _bookings;
    private readonly VillaService _villas;

    public BookingsController(BookingService bookings, VillaService villas)
    {
        _bookings = bookings;
        _villas = villas;
    }

    [HttpGet]
    public async Task<IActionResult> My(string? status, int page = 1, CancellationToken cancellationToken = default)
    {
        if (!IsAuthenticated)
        {
            TempData["Error"] = "Please login to view your bookings.";
            return RedirectToAction("Login", "Account", new { returnUrl = Url.Action(nameof(My), "Bookings") });
        }

        if (!IsCustomer)
        {
            TempData["Error"] = "Only customers can view their bookings.";
            return RedirectToAction("Index", "Home");
        }

        page = page < 1 ? 1 : page;
        var normalizedStatus = string.IsNullOrWhiteSpace(status) ? null : status;
        var response = await _bookings.GetMyAsync(normalizedStatus, page, 10, cancellationToken);
        if (!response.Success)
        {
            TempData["Error"] = ErrorText(response);
        }

        var model = new BookingListViewModel
        {
            Result = response.Data ?? new PagedResult<BookingDto>(),
            Status = normalizedStatus,
            IsOwnerView = false,
            Page = page
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Prefix = "Booking")] CreateBookingViewModel model, CancellationToken cancellationToken)
    {
        if (!IsAuthenticated)
        {
            TempData["Error"] = "Please login to create a booking.";
            return RedirectToAction("Login", "Account", new
            {
                returnUrl = Url.Action("Details", "Villas", new { id = model.VillaId })
            });
        }

        if (!IsCustomer)
        {
            TempData["Error"] = "Only customer accounts can create bookings.";
            return RedirectToAction("Details", "Villas", new { id = model.VillaId });
        }

        if (!ModelState.IsValid)
        {
            return await RenderDetailsAsync(model, cancellationToken);
        }

        var response = await _bookings.CreateAsync(new CreateBookingRequest
        {
            VillaId = model.VillaId,
            CheckIn = model.CheckIn!.Value.Date,
            CheckOut = model.CheckOut!.Value.Date,
            GuestCount = model.GuestCount!.Value
        }, cancellationToken);

        if (!response.Success || response.Data is null)
        {
            AddApiErrors(response);
            TempData["Error"] = ErrorText(response);
            return await RenderDetailsAsync(model, cancellationToken);
        }

        var booking = response.Data;
        TempData["Success"] =
            $"Booking created! Server-calculated price: {ApiUrlHelper.Money(booking.TotalPrice)} for {booking.Nights} night(s). Status: {booking.Status}.";
        return RedirectToAction(nameof(My));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        if (!IsCustomer)
        {
            TempData["Error"] = "Only customers can cancel their bookings.";
            return RedirectToAction("Index", "Home");
        }

        var response = await _bookings.CancelAsync(id, cancellationToken);
        if (response.Success)
        {
            TempData["Success"] = response.Message ?? "Booking cancelled successfully.";
        }
        else
        {
            TempData["Error"] = ErrorText(response);
        }

        return RedirectToAction(nameof(My));
    }

    private async Task<IActionResult> RenderDetailsAsync(CreateBookingViewModel booking, CancellationToken cancellationToken)
    {
        var villaResponse = await _villas.GetByIdAsync(booking.VillaId, cancellationToken);
        if (!villaResponse.Success || villaResponse.Data is null)
        {
            TempData["Error"] = ErrorText(villaResponse);
            return RedirectToAction("Index", "Home");
        }

        var reviewsResponse = await _villas.GetReviewsAsync(booking.VillaId, 1, 5, cancellationToken);
        var model = new VillaDetailsViewModel
        {
            Villa = villaResponse.Data,
            Reviews = reviewsResponse.Data ?? new VillaReviewsDto { VillaId = booking.VillaId, Page = 1, PageSize = 5 },
            Booking = booking
        };

        return View("~/Views/Villas/Details.cshtml", model);
    }
}
