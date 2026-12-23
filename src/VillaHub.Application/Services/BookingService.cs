using FluentValidation;
using VillaHub.Application.Common;
using VillaHub.Application.Common.Email;
using VillaHub.Application.DTOs.Bookings;
using VillaHub.Application.Interfaces;
using VillaHub.Application.Mappings;
using VillaHub.Domain.Entities;
using VillaHub.Domain.Enums;

namespace VillaHub.Application.Services;

public class BookingService : IBookingService
{
    private readonly IBookingRepository _bookings;
    private readonly IVillaRepository _villas;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEmailService _emailService;
    private readonly IValidator<CreateBookingRequest> _createValidator;
    private readonly IValidator<BookingQuery> _queryValidator;

    public BookingService(
        IBookingRepository bookings,
        IVillaRepository villas,
        IUnitOfWork unitOfWork,
        IEmailService emailService,
        IValidator<CreateBookingRequest> createValidator,
        IValidator<BookingQuery> queryValidator)
    {
        _bookings = bookings;
        _villas = villas;
        _unitOfWork = unitOfWork;
        _emailService = emailService;
        _createValidator = createValidator;
        _queryValidator = queryValidator;
    }

    public async Task<Result<BookingDto>> CreateAsync(
        Guid userId,
        string role,
        CreateBookingRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!IsCustomer(role))
        {
            return Result<BookingDto>.Failure(ResultStatus.Forbidden, "Only Customers can create bookings.");
        }

        var validation = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<BookingDto>.Validation(validation.Errors.Select(e => e.ErrorMessage));
        }

        var checkIn = NormalizeUtc(request.CheckIn);
        var checkOut = NormalizeUtc(request.CheckOut);
        var nights = (checkOut.Date - checkIn.Date).Days;
        if (nights < 1)
        {
            return Result<BookingDto>.Validation(new[] { "Check-out date must be after check-in date." });
        }

        var villa = await _villas.GetByIdAsync(request.VillaId, includeInactive: false, cancellationToken);
        if (villa is null)
        {
            return Result<BookingDto>.Failure(ResultStatus.NotFound, "Villa not found.");
        }

        if (request.GuestCount > villa.MaxGuests)
        {
            return Result<BookingDto>.Validation(new[]
            {
                $"Guest count must not exceed the villa capacity of {villa.MaxGuests}."
            });
        }

        if (await _bookings.HasConfirmedOverlapAsync(villa.Id, checkIn, checkOut, null, cancellationToken))
        {
            return Result<BookingDto>.Failure(ResultStatus.Conflict, "Villa is not available for the selected dates.");
        }

        var booking = new Booking
        {
            VillaId = villa.Id,
            CustomerId = userId,
            CheckIn = checkIn,
            CheckOut = checkOut,
            TotalPrice = villa.PricePerNight * nights,
            Status = BookingStatus.Pending,
            GuestCount = request.GuestCount
        };

        await _bookings.AddAsync(booking, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var created = await _bookings.GetDetailAsync(booking.Id, cancellationToken);
        return Result<BookingDto>.Success(created!.ToDto(), "Booking created successfully.");
    }

    public async Task<Result<PagedResult<BookingDto>>> GetMyAsync(
        Guid userId,
        string role,
        BookingQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!IsCustomer(role))
        {
            return Result<PagedResult<BookingDto>>.Failure(ResultStatus.Forbidden, "Only Customers can view their bookings.");
        }

        var validation = await _queryValidator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<PagedResult<BookingDto>>.Validation(validation.Errors.Select(e => e.ErrorMessage));
        }

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize > 50 ? 50 : query.PageSize;
        var (items, totalCount) = await _bookings.GetByCustomerAsync(
            userId,
            query.Status,
            page,
            pageSize,
            cancellationToken);

        return Result<PagedResult<BookingDto>>.Success(ToPagedResult(items, totalCount, page, pageSize));
    }

    public async Task<Result<PagedResult<BookingDto>>> GetOwnerAsync(
        Guid userId,
        string role,
        BookingQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!IsOwner(role))
        {
            return Result<PagedResult<BookingDto>>.Failure(ResultStatus.Forbidden, "Only Owners can view bookings for their villas.");
        }

        var validation = await _queryValidator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<PagedResult<BookingDto>>.Validation(validation.Errors.Select(e => e.ErrorMessage));
        }

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize > 50 ? 50 : query.PageSize;
        var (items, totalCount) = await _bookings.GetByOwnerAsync(
            userId,
            query.Status,
            page,
            pageSize,
            cancellationToken);

        return Result<PagedResult<BookingDto>>.Success(ToPagedResult(items, totalCount, page, pageSize));
    }

    public async Task<Result<BookingDto>> GetByIdAsync(
        Guid id,
        Guid userId,
        string role,
        CancellationToken cancellationToken = default)
    {
        var booking = await _bookings.GetDetailAsync(id, cancellationToken);
        if (booking is null)
        {
            return Result<BookingDto>.Failure(ResultStatus.NotFound, "Booking not found.");
        }

        if (!CanView(booking, userId, role))
        {
            return Result<BookingDto>.Failure(ResultStatus.Forbidden, "You do not have permission to view this booking.");
        }

        return Result<BookingDto>.Success(booking.ToDto());
    }

    public async Task<Result<BookingDto>> ConfirmAsync(
        Guid id,
        Guid userId,
        string role,
        CancellationToken cancellationToken = default)
    {
        var (booking, error) = await GetForOwnerActionAsync(id, userId, role, cancellationToken);
        if (error is not null)
        {
            return error;
        }

        if (booking!.Status != BookingStatus.Pending)
        {
            return Result<BookingDto>.Failure(ResultStatus.ValidationError, "Only pending bookings can be confirmed.");
        }

        if (await _bookings.HasConfirmedOverlapAsync(booking.VillaId, booking.CheckIn, booking.CheckOut, booking.Id, cancellationToken))
        {
            return Result<BookingDto>.Failure(ResultStatus.Conflict, "Villa is already booked for these dates.");
        }

        booking.Status = BookingStatus.Confirmed;
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var nights = (booking.CheckOut.Date - booking.CheckIn.Date).Days;
        var confirmedTemplate = EmailTemplates.BookingConfirmed(
            booking.Customer?.FullName ?? "Guest",
            booking.Villa?.Title ?? "Villa",
            booking.CheckIn,
            booking.CheckOut,
            nights,
            booking.TotalPrice);
        await TrySendEmailAsync(booking.Customer?.Email, confirmedTemplate, cancellationToken);

        return Result<BookingDto>.Success(booking.ToDto(), "Booking confirmed successfully.");
    }

    public async Task<Result<BookingDto>> RejectAsync(
        Guid id,
        Guid userId,
        string role,
        CancellationToken cancellationToken = default)
    {
        var (booking, error) = await GetForOwnerActionAsync(id, userId, role, cancellationToken);
        if (error is not null)
        {
            return error;
        }

        if (booking!.Status != BookingStatus.Pending)
        {
            return Result<BookingDto>.Failure(ResultStatus.ValidationError, "Only pending bookings can be rejected.");
        }

        booking.Status = BookingStatus.Rejected;
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var rejectedTemplate = EmailTemplates.BookingRejected(
            booking.Customer?.FullName ?? "Guest",
            booking.Villa?.Title ?? "Villa",
            booking.CheckIn,
            booking.CheckOut);
        await TrySendEmailAsync(booking.Customer?.Email, rejectedTemplate, cancellationToken);

        return Result<BookingDto>.Success(booking.ToDto(), "Booking rejected successfully.");
    }

    public async Task<Result<BookingDto>> CancelAsync(
        Guid id,
        Guid userId,
        string role,
        CancellationToken cancellationToken = default)
    {
        var booking = await _bookings.GetByIdAsync(id, cancellationToken);
        if (booking is null)
        {
            return Result<BookingDto>.Failure(ResultStatus.NotFound, "Booking not found.");
        }

        if (!CanCancel(booking, userId, role))
        {
            return Result<BookingDto>.Failure(ResultStatus.Forbidden, "You do not have permission to cancel this booking.");
        }

        if (booking.Status is not (BookingStatus.Pending or BookingStatus.Confirmed))
        {
            return Result<BookingDto>.Failure(ResultStatus.ValidationError, "Only pending or confirmed bookings can be cancelled.");
        }

        booking.Status = BookingStatus.Cancelled;
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<BookingDto>.Success(booking.ToDto(), "Booking cancelled successfully.");
    }

    private async Task<(Booking? Booking, Result<BookingDto>? Error)> GetForOwnerActionAsync(
        Guid id,
        Guid userId,
        string role,
        CancellationToken cancellationToken)
    {
        if (!IsOwner(role))
        {
            return (null, Result<BookingDto>.Failure(ResultStatus.Forbidden, "Only the villa Owner can manage booking requests."));
        }

        var booking = await _bookings.GetByIdAsync(id, cancellationToken);
        if (booking is null)
        {
            return (null, Result<BookingDto>.Failure(ResultStatus.NotFound, "Booking not found."));
        }

        if (booking.Villa.OwnerId != userId)
        {
            return (null, Result<BookingDto>.Failure(ResultStatus.Forbidden, "You do not have permission to manage this booking."));
        }

        return (booking, null);
    }

    private static bool CanView(Booking booking, Guid userId, string role)
    {
        if (IsAdmin(role))
        {
            return true;
        }

        if (IsOwner(role) && booking.Villa.OwnerId == userId)
        {
            return true;
        }

        return IsCustomer(role) && booking.CustomerId == userId;
    }

    private static bool CanCancel(Booking booking, Guid userId, string role)
    {
        if (IsAdmin(role))
        {
            return true;
        }

        if (IsOwner(role) && booking.Villa.OwnerId == userId)
        {
            return true;
        }

        return IsCustomer(role) && booking.CustomerId == userId;
    }

    private static PagedResult<BookingDto> ToPagedResult(
        IReadOnlyList<Booking> items,
        int totalCount,
        int page,
        int pageSize) => new()
        {
            Items = items.Select(b => b.ToDto()).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize)
        };

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private async Task TrySendEmailAsync(string? email, EmailTemplate template, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return;
        }

        try
        {
            await _emailService.SendEmailAsync(
                email,
                template.Subject,
                template.HtmlBody,
                template.PlainTextBody,
                cancellationToken);
        }
        catch
        {
            // Booking state is already saved. Email failures are logged by the email service and must not roll it back.
        }
    }

    private static bool IsAdmin(string role) => role.Equals("Admin", StringComparison.OrdinalIgnoreCase);
    private static bool IsOwner(string role) => role.Equals("Owner", StringComparison.OrdinalIgnoreCase);
    private static bool IsCustomer(string role) => role.Equals("Customer", StringComparison.OrdinalIgnoreCase);
}
