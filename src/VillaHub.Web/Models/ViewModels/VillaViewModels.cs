using System.ComponentModel.DataAnnotations;
using VillaHub.Web.Models.Api;

namespace VillaHub.Web.Models.ViewModels;

public class VillaDetailsViewModel
{
    public VillaDto Villa { get; set; } = new();
    public VillaReviewsDto Reviews { get; set; } = new();
    public CreateBookingViewModel Booking { get; set; } = new();
}

public class CreateBookingViewModel : IValidatableObject
{
    public Guid VillaId { get; set; }

    [Required(ErrorMessage = "Check-in date is required.")]
    [DataType(DataType.Date)]
    [Display(Name = "Check-in")]
    public DateTime? CheckIn { get; set; }

    [Required(ErrorMessage = "Check-out date is required.")]
    [DataType(DataType.Date)]
    [Display(Name = "Check-out")]
    public DateTime? CheckOut { get; set; }

    [Required(ErrorMessage = "Guest count is required.")]
    [Range(1, 1000, ErrorMessage = "Guest count must be greater than 0.")]
    [Display(Name = "Guests")]
    public int? GuestCount { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CheckIn.HasValue && CheckOut.HasValue && CheckOut.Value.Date <= CheckIn.Value.Date)
        {
            yield return new ValidationResult(
                "Check-out date must be after check-in date.",
                new[] { nameof(CheckOut) });
        }
    }
}

public class VillaFormViewModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Title is required.")]
    [StringLength(200, ErrorMessage = "Title must not exceed 200 characters.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required.")]
    [StringLength(2000, ErrorMessage = "Description must not exceed 2000 characters.")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Address is required.")]
    [StringLength(500, ErrorMessage = "Address must not exceed 500 characters.")]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "City is required.")]
    [StringLength(100, ErrorMessage = "City must not exceed 100 characters.")]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "Price per night is required.")]
    [Range(0.01, 1000000, ErrorMessage = "Price per night must be greater than 0.")]
    [Display(Name = "Price per night")]
    public decimal? PricePerNight { get; set; }

    [Required(ErrorMessage = "Bedrooms is required.")]
    [Range(0, 100, ErrorMessage = "Bedrooms must be 0 or more.")]
    [Display(Name = "Bedrooms")]
    public int? Bedrooms { get; set; }

    [Required(ErrorMessage = "Bathrooms is required.")]
    [Range(0, 100, ErrorMessage = "Bathrooms must be 0 or more.")]
    [Display(Name = "Bathrooms")]
    public int? Bathrooms { get; set; }

    [Required(ErrorMessage = "Max guests is required.")]
    [Range(1, 1000, ErrorMessage = "Max guests must be greater than 0.")]
    [Display(Name = "Max guests")]
    public int? MaxGuests { get; set; }

    public List<Guid> SelectedAmenityIds { get; set; } = new();
    public List<AmenityOptionViewModel> AmenityOptions { get; set; } = new();
}

public class AmenityOptionViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool Selected { get; set; }
}

public class OwnerVillasViewModel
{
    public List<VillaDto> Villas { get; set; } = new();
}
