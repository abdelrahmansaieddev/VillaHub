using Microsoft.AspNetCore.Mvc;
using VillaHub.Web.Models.Api;
using VillaHub.Web.Models.ViewModels;
using VillaHub.Web.Services;

namespace VillaHub.Web.Controllers;

public class OwnerController : WebControllerBase
{
    private readonly VillaService _villas;
    private readonly BookingService _bookings;

    public OwnerController(VillaService villas, BookingService bookings)
    {
        _villas = villas;
        _bookings = bookings;
    }

    [HttpGet]
    public async Task<IActionResult> Villas(CancellationToken cancellationToken)
    {
        var denied = RequireOwner("Villas");
        if (denied is not null)
        {
            return denied;
        }

        var response = await _villas.GetOwnerVillasAsync(UserId!.Value, cancellationToken);
        if (!response.Success)
        {
            TempData["Error"] = ErrorText(response);
        }

        return View(new OwnerVillasViewModel { Villas = response.Data ?? new List<VillaDto>() });
    }

    [HttpGet]
    public async Task<IActionResult> CreateVilla(CancellationToken cancellationToken)
    {
        var denied = RequireOwner("CreateVilla");
        if (denied is not null)
        {
            return denied;
        }

        var model = new VillaFormViewModel
        {
            Bedrooms = 0,
            Bathrooms = 0,
            MaxGuests = 2
        };

        await LoadAmenityOptionsAsync(model, cancellationToken);
        ViewData["FormTitle"] = "Create Villa";
        ViewData["SubmitText"] = "Create Villa";
        return View("VillaForm", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateVilla(VillaFormViewModel model, CancellationToken cancellationToken)
    {
        var denied = RequireOwner("CreateVilla");
        if (denied is not null)
        {
            return denied;
        }

        await LoadAmenityOptionsAsync(model, cancellationToken);
        ViewData["FormTitle"] = "Create Villa";
        ViewData["SubmitText"] = "Create Villa";

        if (!ModelState.IsValid)
        {
            return View("VillaForm", model);
        }

        var response = await _villas.CreateVillaAsync(new CreateVillaRequest
        {
            Title = model.Title,
            Description = model.Description,
            Address = model.Address,
            City = model.City,
            PricePerNight = model.PricePerNight!.Value,
            Bedrooms = model.Bedrooms!.Value,
            Bathrooms = model.Bathrooms!.Value,
            MaxGuests = model.MaxGuests!.Value,
            AmenityIds = model.SelectedAmenityIds.Distinct().ToList()
        }, cancellationToken);

        if (!response.Success)
        {
            AddApiErrors(response);
            return View("VillaForm", model);
        }

        TempData["Success"] = response.Message ?? "Villa created successfully.";
        return RedirectToAction(nameof(Villas));
    }

    [HttpGet]
    public async Task<IActionResult> EditVilla(Guid id, CancellationToken cancellationToken)
    {
        var denied = RequireOwner("Villas");
        if (denied is not null)
        {
            return denied;
        }

        var response = await _villas.GetByIdAsync(id, cancellationToken);
        if (!response.Success || response.Data is null)
        {
            TempData["Error"] = ErrorText(response);
            return RedirectToAction(nameof(Villas));
        }

        var villa = response.Data;
        if (villa.OwnerId != UserId)
        {
            TempData["Error"] = "You can only edit your own villas.";
            return RedirectToAction(nameof(Villas));
        }

        var model = new VillaFormViewModel
        {
            Id = villa.Id,
            Title = villa.Title,
            Description = villa.Description,
            Address = villa.Address,
            City = villa.City,
            PricePerNight = villa.PricePerNight,
            Bedrooms = villa.Bedrooms,
            Bathrooms = villa.Bathrooms,
            MaxGuests = villa.MaxGuests,
            SelectedAmenityIds = villa.Amenities.Select(a => a.Id).ToList()
        };

        await LoadAmenityOptionsAsync(model, cancellationToken);
        ViewData["FormTitle"] = "Edit Villa";
        ViewData["SubmitText"] = "Save Changes";
        return View("VillaForm", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditVilla(Guid id, VillaFormViewModel model, CancellationToken cancellationToken)
    {
        var denied = RequireOwner("Villas");
        if (denied is not null)
        {
            return denied;
        }

        model.Id = id;
        await LoadAmenityOptionsAsync(model, cancellationToken);
        ViewData["FormTitle"] = "Edit Villa";
        ViewData["SubmitText"] = "Save Changes";

        if (!ModelState.IsValid)
        {
            return View("VillaForm", model);
        }

        var response = await _villas.UpdateVillaAsync(id, new UpdateVillaRequest
        {
            Title = model.Title,
            Description = model.Description,
            Address = model.Address,
            City = model.City,
            PricePerNight = model.PricePerNight!.Value,
            Bedrooms = model.Bedrooms!.Value,
            Bathrooms = model.Bathrooms!.Value,
            MaxGuests = model.MaxGuests!.Value,
            AmenityIds = model.SelectedAmenityIds.Distinct().ToList()
        }, cancellationToken);

        if (!response.Success)
        {
            AddApiErrors(response);
            return View("VillaForm", model);
        }

        TempData["Success"] = response.Message ?? "Villa updated successfully.";
        return RedirectToAction(nameof(Villas));
    }

    [HttpGet]
    public async Task<IActionResult> Bookings(string? status, int page = 1, CancellationToken cancellationToken = default)
    {
        var denied = RequireOwner("Bookings");
        if (denied is not null)
        {
            return denied;
        }

        page = page < 1 ? 1 : page;
        var normalizedStatus = string.IsNullOrWhiteSpace(status) ? null : status;
        var response = await _bookings.GetOwnerAsync(normalizedStatus, page, 10, cancellationToken);
        if (!response.Success)
        {
            TempData["Error"] = ErrorText(response);
        }

        var model = new BookingListViewModel
        {
            Result = response.Data ?? new PagedResult<BookingDto>(),
            Status = normalizedStatus,
            IsOwnerView = true,
            Page = page
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmBooking(Guid id, string? status, int page, CancellationToken cancellationToken)
    {
        var denied = RequireOwner("Bookings");
        if (denied is not null)
        {
            return denied;
        }

        var response = await _bookings.ConfirmAsync(id, cancellationToken);
        if (response.Success)
        {
            TempData["Success"] = response.Message ?? "Booking confirmed successfully.";
        }
        else
        {
            TempData["Error"] = ErrorText(response);
        }

        return RedirectToAction(nameof(Bookings), new { status, page = page < 1 ? 1 : page });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectBooking(Guid id, string? status, int page, CancellationToken cancellationToken)
    {
        var denied = RequireOwner("Bookings");
        if (denied is not null)
        {
            return denied;
        }

        var response = await _bookings.RejectAsync(id, cancellationToken);
        if (response.Success)
        {
            TempData["Success"] = response.Message ?? "Booking rejected successfully.";
        }
        else
        {
            TempData["Error"] = ErrorText(response);
        }

        return RedirectToAction(nameof(Bookings), new { status, page = page < 1 ? 1 : page });
    }

    private IActionResult? RequireOwner(string returnAction)
    {
        if (!IsAuthenticated)
        {
            TempData["Error"] = "Please login with an owner account.";
            return RedirectToAction("Login", "Account", new { returnUrl = Url.Action(returnAction, "Owner") });
        }

        if (!IsOwner)
        {
            TempData["Error"] = "Only owners can access this page.";
            return RedirectToAction("Index", "Home");
        }

        return null;
    }

    private async Task LoadAmenityOptionsAsync(VillaFormViewModel model, CancellationToken cancellationToken)
    {
        var response = await _villas.GetAmenitiesAsync(cancellationToken);
        if (!response.Success || response.Data is null)
        {
            TempData["Error"] = ErrorText(response);
            model.AmenityOptions = new List<AmenityOptionViewModel>();
            return;
        }

        var selected = new HashSet<Guid>(model.SelectedAmenityIds);
        model.AmenityOptions = response.Data
            .Select(a => new AmenityOptionViewModel
            {
                Id = a.Id,
                Name = a.Name,
                Selected = selected.Contains(a.Id)
            })
            .ToList();
    }
}
