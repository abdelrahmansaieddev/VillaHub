using Moq;
using VillaHub.Application.Common;
using VillaHub.Application.DTOs.Reviews;
using VillaHub.Application.Interfaces;
using VillaHub.Application.Services;
using VillaHub.Application.Validators.Reviews;
using VillaHub.Domain.Entities;
using VillaHub.Domain.Enums;
using Xunit;

namespace VillaHub.UnitTests;

public class ReviewServiceTests
{
    private readonly Mock<IReviewRepository> _reviews = new();
    private readonly Mock<IBookingRepository> _bookings = new();
    private readonly Mock<IVillaRepository> _villas = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    public ReviewServiceTests()
    {
        _unitOfWork
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
    }

    private ReviewService CreateService() => new(
        _reviews.Object,
        _bookings.Object,
        _villas.Object,
        _unitOfWork.Object,
        new CreateReviewRequestValidator(),
        new ReviewQueryValidator());

    private static Booking CreateBooking(BookingStatus status, Guid customerId, DateTime checkOut) => new()
    {
        Id = Guid.NewGuid(),
        VillaId = Guid.NewGuid(),
        CustomerId = customerId,
        Status = status,
        CheckIn = checkOut.AddDays(-2),
        CheckOut = checkOut,
        TotalPrice = 200m,
        GuestCount = 2
    };

    private void SetupBooking(Booking booking)
    {
        _bookings
            .Setup(b => b.GetDetailAsync(booking.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(booking);
    }

    private Review? _added;

    private void SetupReviewAdd(bool alreadyReviewed = false)
    {
        _added = null;
        _reviews
            .Setup(r => r.ExistsForBookingAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(alreadyReviewed);

        _reviews
            .Setup(r => r.AddAsync(It.IsAny<Review>(), It.IsAny<CancellationToken>()))
            .Callback<Review, CancellationToken>((review, _) =>
            {
                review.Customer = new User { FullName = "Customer A" };
                _added = review;
            })
            .Returns(Task.CompletedTask);
        _reviews
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(_added));
    }

    [Fact]
    public async Task CreateAsync_ConfirmedBookingWithFutureCheckout_ReturnsValidationError()
    {
        var customerId = Guid.NewGuid();
        var booking = CreateBooking(BookingStatus.Confirmed, customerId, DateTime.UtcNow.AddDays(1));
        SetupBooking(booking);
        SetupReviewAdd();

        var result = await CreateService().CreateAsync(customerId, "Customer", new CreateReviewRequest
        {
            BookingId = booking.Id,
            Rating = 5,
            Comment = "Too early"
        });

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.ValidationError, result.Status);
        _reviews.Verify(r => r.AddAsync(It.IsAny<Review>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_PendingBookingAfterCheckout_ReturnsValidationError()
    {
        var customerId = Guid.NewGuid();
        var booking = CreateBooking(BookingStatus.Pending, customerId, DateTime.UtcNow.AddDays(-1));
        SetupBooking(booking);
        SetupReviewAdd();

        var result = await CreateService().CreateAsync(customerId, "Customer", new CreateReviewRequest
        {
            BookingId = booking.Id,
            Rating = 5,
            Comment = "Not confirmed"
        });

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.ValidationError, result.Status);
        _reviews.Verify(r => r.AddAsync(It.IsAny<Review>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_CancelledBookingAfterCheckout_ReturnsValidationError()
    {
        var customerId = Guid.NewGuid();
        var booking = CreateBooking(BookingStatus.Cancelled, customerId, DateTime.UtcNow.AddDays(-1));
        SetupBooking(booking);
        SetupReviewAdd();

        var result = await CreateService().CreateAsync(customerId, "Customer", new CreateReviewRequest
        {
            BookingId = booking.Id,
            Rating = 5,
            Comment = "Cancelled stay"
        });

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.ValidationError, result.Status);
        _reviews.Verify(r => r.AddAsync(It.IsAny<Review>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ConfirmedBookingAfterCheckout_Succeeds()
    {
        var customerId = Guid.NewGuid();
        var booking = CreateBooking(BookingStatus.Confirmed, customerId, DateTime.UtcNow.AddDays(-1));
        SetupBooking(booking);
        SetupReviewAdd();

        var result = await CreateService().CreateAsync(customerId, "Customer", new CreateReviewRequest
        {
            BookingId = booking.Id,
            Rating = 5,
            Comment = "  Great stay  "
        });

        Assert.True(result.IsSuccess);
        Assert.Equal(ResultStatus.Success, result.Status);
        Assert.NotNull(_added);
        Assert.Equal(booking.Id, _added!.BookingId);
        Assert.Equal(booking.VillaId, _added.VillaId);
        Assert.Equal(customerId, _added.CustomerId);
        Assert.Equal(5, _added.Rating);
        Assert.Equal("Great stay", _added.Comment);
        Assert.Equal(BookingStatus.Confirmed, booking.Status);
        Assert.Equal(5, result.Data!.Rating);
        Assert.Equal("Customer A", result.Data.CustomerName);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_CompletedBooking_Succeeds()
    {
        var customerId = Guid.NewGuid();
        var booking = CreateBooking(BookingStatus.Completed, customerId, DateTime.UtcNow.AddDays(5));
        SetupBooking(booking);
        SetupReviewAdd();

        var result = await CreateService().CreateAsync(customerId, "Customer", new CreateReviewRequest
        {
            BookingId = booking.Id,
            Rating = 4,
            Comment = "Completed stay"
        });

        Assert.True(result.IsSuccess);
        _reviews.Verify(r => r.AddAsync(It.IsAny<Review>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_BookingAlreadyReviewed_ReturnsConflict()
    {
        var customerId = Guid.NewGuid();
        var booking = CreateBooking(BookingStatus.Completed, customerId, DateTime.UtcNow.AddDays(-1));
        SetupBooking(booking);
        SetupReviewAdd(alreadyReviewed: true);

        var result = await CreateService().CreateAsync(customerId, "Customer", new CreateReviewRequest
        {
            BookingId = booking.Id,
            Rating = 5,
            Comment = "Second review"
        });

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.Conflict, result.Status);
        _reviews.Verify(r => r.AddAsync(It.IsAny<Review>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_AnotherCustomersBooking_ReturnsForbidden()
    {
        var customerId = Guid.NewGuid();
        var booking = CreateBooking(BookingStatus.Completed, Guid.NewGuid(), DateTime.UtcNow.AddDays(-1));
        SetupBooking(booking);
        SetupReviewAdd();

        var result = await CreateService().CreateAsync(customerId, "Customer", new CreateReviewRequest
        {
            BookingId = booking.Id,
            Rating = 5,
            Comment = "Not mine"
        });

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.Forbidden, result.Status);
        _reviews.Verify(r => r.AddAsync(It.IsAny<Review>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_RatingOutOfRange_ReturnsValidationError()
    {
        var customerId = Guid.NewGuid();
        var booking = CreateBooking(BookingStatus.Completed, customerId, DateTime.UtcNow.AddDays(-1));
        SetupBooking(booking);
        SetupReviewAdd();

        var result = await CreateService().CreateAsync(customerId, "Customer", new CreateReviewRequest
        {
            BookingId = booking.Id,
            Rating = 6,
            Comment = "Bad rating"
        });

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.ValidationError, result.Status);
        _bookings.Verify(b => b.GetDetailAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_NonCustomerRole_ReturnsForbidden()
    {
        var result = await CreateService().CreateAsync(Guid.NewGuid(), "Owner", new CreateReviewRequest
        {
            BookingId = Guid.NewGuid(),
            Rating = 5,
            Comment = "Owner review"
        });

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.Forbidden, result.Status);
    }
}
