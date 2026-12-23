using Moq;
using VillaHub.Application.Common;
using VillaHub.Application.Common.Email;
using VillaHub.Application.DTOs.Bookings;
using VillaHub.Application.Interfaces;
using VillaHub.Application.Services;
using VillaHub.Application.Validators.Bookings;
using VillaHub.Domain.Entities;
using VillaHub.Domain.Enums;
using Xunit;

namespace VillaHub.UnitTests;

public class BookingServiceTests
{
    private readonly Mock<IBookingRepository> _bookings = new();
    private readonly Mock<IVillaRepository> _villas = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IEmailService> _emailService = new();

    public BookingServiceTests()
    {
        _unitOfWork
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _emailService
            .Setup(e => e.SendEmailAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(EmailSendResult.Success());
    }

    private BookingService CreateService() => new(
        _bookings.Object,
        _villas.Object,
        _unitOfWork.Object,
        _emailService.Object,
        new CreateBookingRequestValidator(),
        new BookingQueryValidator());

    private static Booking CreateBooking(
        BookingStatus status,
        Guid ownerId,
        Guid customerId,
        DateTime? checkIn = null,
        DateTime? checkOut = null)
    {
        var villa = new Villa
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            Title = "Test Villa",
            PricePerNight = 120m,
            MaxGuests = 4,
            IsActive = true
        };

        return new Booking
        {
            Id = Guid.NewGuid(),
            VillaId = villa.Id,
            Villa = villa,
            CustomerId = customerId,
            Customer = new User { Id = customerId, FullName = "Test Customer" },
            CheckIn = checkIn ?? new DateTime(2030, 1, 10, 15, 0, 0, DateTimeKind.Utc),
            CheckOut = checkOut ?? new DateTime(2030, 1, 13, 11, 0, 0, DateTimeKind.Utc),
            TotalPrice = 360m,
            Status = status,
            GuestCount = 2
        };
    }

    [Fact]
    public async Task CreateAsync_CalculatesTotalPriceOnServer()
    {
        var customerId = Guid.NewGuid();
        var villaId = Guid.NewGuid();
        var villa = new Villa
        {
            Id = villaId,
            OwnerId = Guid.NewGuid(),
            Title = "Sea View",
            PricePerNight = 150.25m,
            MaxGuests = 4,
            IsActive = true
        };

        _villas
            .Setup(v => v.GetByIdAsync(villaId, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(villa);
        _bookings
            .Setup(b => b.HasConfirmedOverlapAsync(villaId, It.IsAny<DateTime>(), It.IsAny<DateTime>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        Booking? added = null;
        _bookings
            .Setup(b => b.AddAsync(It.IsAny<Booking>(), It.IsAny<CancellationToken>()))
            .Callback<Booking, CancellationToken>((booking, _) =>
            {
                added = booking;
                booking.Villa = villa;
                booking.Customer = new User { FullName = "Test Customer" };
            })
            .Returns(Task.CompletedTask);
        _bookings
            .Setup(b => b.GetDetailAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult<Booking?>(added));

        var request = new CreateBookingRequest
        {
            VillaId = villaId,
            CheckIn = new DateTime(2030, 1, 10, 15, 0, 0, DateTimeKind.Utc),
            CheckOut = new DateTime(2030, 1, 13, 11, 0, 0, DateTimeKind.Utc),
            GuestCount = 2
        };

        var result = await CreateService().CreateAsync(customerId, "Customer", request);

        Assert.True(result.IsSuccess);
        Assert.Equal(ResultStatus.Success, result.Status);
        Assert.NotNull(added);
        Assert.Equal(450.75m, added!.TotalPrice); // 3 nights x 150.25
        Assert.Equal(BookingStatus.Pending, added.Status);
        Assert.Equal(customerId, added.CustomerId);
        Assert.Equal(villaId, added.VillaId);
        Assert.Equal(3, result.Data!.Nights);
        Assert.Equal(450.75m, result.Data.TotalPrice);
        Assert.Equal("Pending", result.Data.Status);
        Assert.Equal("Sea View", result.Data.VillaTitle);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_OverlappingConfirmedBooking_ReturnsConflict()
    {
        var customerId = Guid.NewGuid();
        var villaId = Guid.NewGuid();
        var villa = new Villa { Id = villaId, OwnerId = Guid.NewGuid(), PricePerNight = 100m, MaxGuests = 4, IsActive = true };

        _villas.Setup(v => v.GetByIdAsync(villaId, false, It.IsAny<CancellationToken>())).ReturnsAsync(villa);
        _bookings
            .Setup(b => b.HasConfirmedOverlapAsync(villaId, It.IsAny<DateTime>(), It.IsAny<DateTime>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var request = new CreateBookingRequest
        {
            VillaId = villaId,
            CheckIn = new DateTime(2030, 1, 10, 15, 0, 0, DateTimeKind.Utc),
            CheckOut = new DateTime(2030, 1, 13, 11, 0, 0, DateTimeKind.Utc),
            GuestCount = 2
        };

        var result = await CreateService().CreateAsync(customerId, "Customer", request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.Conflict, result.Status);
        _bookings.Verify(b => b.AddAsync(It.IsAny<Booking>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_GuestCountAboveVillaCapacity_ReturnsValidationError()
    {
        var villaId = Guid.NewGuid();
        var villa = new Villa { Id = villaId, OwnerId = Guid.NewGuid(), PricePerNight = 100m, MaxGuests = 4, IsActive = true };
        _villas.Setup(v => v.GetByIdAsync(villaId, false, It.IsAny<CancellationToken>())).ReturnsAsync(villa);

        var request = new CreateBookingRequest
        {
            VillaId = villaId,
            CheckIn = new DateTime(2030, 1, 10, 15, 0, 0, DateTimeKind.Utc),
            CheckOut = new DateTime(2030, 1, 13, 11, 0, 0, DateTimeKind.Utc),
            GuestCount = 5
        };

        var result = await CreateService().CreateAsync(Guid.NewGuid(), "Customer", request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.ValidationError, result.Status);
        _bookings.Verify(b => b.AddAsync(It.IsAny<Booking>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_InactiveOrMissingVilla_ReturnsNotFound()
    {
        var villaId = Guid.NewGuid();
        _villas.Setup(v => v.GetByIdAsync(villaId, false, It.IsAny<CancellationToken>())).ReturnsAsync((Villa?)null);

        var request = new CreateBookingRequest
        {
            VillaId = villaId,
            CheckIn = new DateTime(2030, 1, 10, 15, 0, 0, DateTimeKind.Utc),
            CheckOut = new DateTime(2030, 1, 13, 11, 0, 0, DateTimeKind.Utc),
            GuestCount = 1
        };

        var result = await CreateService().CreateAsync(Guid.NewGuid(), "Customer", request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.NotFound, result.Status);
        _bookings.Verify(b => b.AddAsync(It.IsAny<Booking>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_PastCheckIn_ReturnsValidationError()
    {
        var request = new CreateBookingRequest
        {
            VillaId = Guid.NewGuid(),
            CheckIn = DateTime.UtcNow.AddDays(-1),
            CheckOut = DateTime.UtcNow.AddDays(2),
            GuestCount = 1
        };

        var result = await CreateService().CreateAsync(Guid.NewGuid(), "Customer", request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.ValidationError, result.Status);
        _villas.Verify(v => v.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_CheckOutNotAfterCheckIn_ReturnsValidationError()
    {
        var request = new CreateBookingRequest
        {
            VillaId = Guid.NewGuid(),
            CheckIn = new DateTime(2030, 1, 13, 15, 0, 0, DateTimeKind.Utc),
            CheckOut = new DateTime(2030, 1, 12, 11, 0, 0, DateTimeKind.Utc),
            GuestCount = 1
        };

        var result = await CreateService().CreateAsync(Guid.NewGuid(), "Customer", request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.ValidationError, result.Status);
    }

    [Fact]
    public async Task CreateAsync_NonCustomerRole_ReturnsForbidden()
    {
        var request = new CreateBookingRequest
        {
            VillaId = Guid.NewGuid(),
            CheckIn = new DateTime(2030, 1, 10, 15, 0, 0, DateTimeKind.Utc),
            CheckOut = new DateTime(2030, 1, 13, 11, 0, 0, DateTimeKind.Utc),
            GuestCount = 1
        };

        var result = await CreateService().CreateAsync(Guid.NewGuid(), "Owner", request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.Forbidden, result.Status);
    }

    [Theory]
    [InlineData(BookingStatus.Cancelled)]
    [InlineData(BookingStatus.Rejected)]
    [InlineData(BookingStatus.Completed)]
    [InlineData(BookingStatus.Confirmed)]
    public async Task ConfirmAsync_NonPendingBooking_ReturnsValidationError(BookingStatus status)
    {
        var ownerId = Guid.NewGuid();
        var booking = CreateBooking(status, ownerId, Guid.NewGuid());

        _bookings.Setup(b => b.GetByIdAsync(booking.Id, It.IsAny<CancellationToken>())).ReturnsAsync(booking);

        var result = await CreateService().ConfirmAsync(booking.Id, ownerId, "Owner");

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.ValidationError, result.Status);
        Assert.Equal(status, booking.Status);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ConfirmAsync_PendingBooking_ConfirmsAndRechecksOverlap()
    {
        var ownerId = Guid.NewGuid();
        var booking = CreateBooking(BookingStatus.Pending, ownerId, Guid.NewGuid());

        _bookings.Setup(b => b.GetByIdAsync(booking.Id, It.IsAny<CancellationToken>())).ReturnsAsync(booking);
        _bookings
            .Setup(b => b.HasConfirmedOverlapAsync(booking.VillaId, booking.CheckIn, booking.CheckOut, booking.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await CreateService().ConfirmAsync(booking.Id, ownerId, "Owner");

        Assert.True(result.IsSuccess);
        Assert.Equal(BookingStatus.Confirmed, booking.Status);
        Assert.Equal("Confirmed", result.Data!.Status);
        _bookings.Verify(
            b => b.HasConfirmedOverlapAsync(booking.VillaId, booking.CheckIn, booking.CheckOut, booking.Id, It.IsAny<CancellationToken>()),
            Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ConfirmAsync_OverlapFoundAtConfirmation_ReturnsConflict()
    {
        var ownerId = Guid.NewGuid();
        var booking = CreateBooking(BookingStatus.Pending, ownerId, Guid.NewGuid());

        _bookings.Setup(b => b.GetByIdAsync(booking.Id, It.IsAny<CancellationToken>())).ReturnsAsync(booking);
        _bookings
            .Setup(b => b.HasConfirmedOverlapAsync(booking.VillaId, booking.CheckIn, booking.CheckOut, booking.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await CreateService().ConfirmAsync(booking.Id, ownerId, "Owner");

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.Conflict, result.Status);
        Assert.Equal(BookingStatus.Pending, booking.Status);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(BookingStatus.Completed)]
    [InlineData(BookingStatus.Cancelled)]
    [InlineData(BookingStatus.Rejected)]
    public async Task CancelAsync_NonCancellableBooking_ReturnsValidationError(BookingStatus status)
    {
        var customerId = Guid.NewGuid();
        var booking = CreateBooking(status, Guid.NewGuid(), customerId);

        _bookings.Setup(b => b.GetByIdAsync(booking.Id, It.IsAny<CancellationToken>())).ReturnsAsync(booking);

        var result = await CreateService().CancelAsync(booking.Id, customerId, "Customer");

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.ValidationError, result.Status);
        Assert.Equal(status, booking.Status);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(BookingStatus.Pending)]
    [InlineData(BookingStatus.Confirmed)]
    public async Task CancelAsync_PendingOrConfirmedBooking_Cancels(BookingStatus status)
    {
        var customerId = Guid.NewGuid();
        var booking = CreateBooking(status, Guid.NewGuid(), customerId);

        _bookings.Setup(b => b.GetByIdAsync(booking.Id, It.IsAny<CancellationToken>())).ReturnsAsync(booking);

        var result = await CreateService().CancelAsync(booking.Id, customerId, "Customer");

        Assert.True(result.IsSuccess);
        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        Assert.Equal("Cancelled", result.Data!.Status);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ConfirmAsync_AnotherOwnersBooking_ReturnsForbidden()
    {
        var ownerId = Guid.NewGuid();
        var otherOwnerId = Guid.NewGuid();
        var booking = CreateBooking(BookingStatus.Pending, otherOwnerId, Guid.NewGuid());

        _bookings.Setup(b => b.GetByIdAsync(booking.Id, It.IsAny<CancellationToken>())).ReturnsAsync(booking);

        var result = await CreateService().ConfirmAsync(booking.Id, ownerId, "Owner");

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.Forbidden, result.Status);
        Assert.Equal(BookingStatus.Pending, booking.Status);
        _bookings.Verify(
            b => b.HasConfirmedOverlapAsync(It.IsAny<Guid>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RejectAsync_AnotherOwnersBooking_ReturnsForbidden()
    {
        var ownerId = Guid.NewGuid();
        var booking = CreateBooking(BookingStatus.Pending, Guid.NewGuid(), Guid.NewGuid());

        _bookings.Setup(b => b.GetByIdAsync(booking.Id, It.IsAny<CancellationToken>())).ReturnsAsync(booking);

        var result = await CreateService().RejectAsync(booking.Id, ownerId, "Owner");

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.Forbidden, result.Status);
        Assert.Equal(BookingStatus.Pending, booking.Status);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CancelAsync_AnotherCustomersBooking_ReturnsForbidden()
    {
        var customerId = Guid.NewGuid();
        var booking = CreateBooking(BookingStatus.Confirmed, Guid.NewGuid(), Guid.NewGuid());

        _bookings.Setup(b => b.GetByIdAsync(booking.Id, It.IsAny<CancellationToken>())).ReturnsAsync(booking);

        var result = await CreateService().CancelAsync(booking.Id, customerId, "Customer");

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.Forbidden, result.Status);
        Assert.Equal(BookingStatus.Confirmed, booking.Status);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CancelAsync_VillaOwnerCanCancelCustomersBooking()
    {
        var ownerId = Guid.NewGuid();
        var booking = CreateBooking(BookingStatus.Confirmed, ownerId, Guid.NewGuid());

        _bookings.Setup(b => b.GetByIdAsync(booking.Id, It.IsAny<CancellationToken>())).ReturnsAsync(booking);

        var result = await CreateService().CancelAsync(booking.Id, ownerId, "Owner");

        Assert.True(result.IsSuccess);
        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_UnrelatedCustomer_ReturnsForbidden()
    {
        var booking = CreateBooking(BookingStatus.Confirmed, Guid.NewGuid(), Guid.NewGuid());
        _bookings.Setup(b => b.GetDetailAsync(booking.Id, It.IsAny<CancellationToken>())).ReturnsAsync(booking);

        var result = await CreateService().GetByIdAsync(booking.Id, Guid.NewGuid(), "Customer");

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.Forbidden, result.Status);
    }
}
