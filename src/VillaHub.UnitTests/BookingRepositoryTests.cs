using Microsoft.EntityFrameworkCore;
using VillaHub.Domain.Entities;
using VillaHub.Domain.Enums;
using VillaHub.Infrastructure.Persistence;
using VillaHub.Infrastructure.Persistence.Repositories;
using Xunit;

namespace VillaHub.UnitTests;

public class BookingRepositoryTests
{
    private static readonly Guid VillaId = Guid.NewGuid();
    private static readonly Guid OtherVillaId = Guid.NewGuid();
    private static readonly Guid CustomerId = Guid.NewGuid();

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"VillaHubUnitTests_{Guid.NewGuid():N}")
            .Options;
        return new AppDbContext(options);
    }

    private static DateTime Utc(int day, int hour) => new(2030, 1, day, hour, 0, 0, DateTimeKind.Utc);

    private static Booking NewBooking(
        BookingStatus status,
        DateTime checkIn,
        DateTime checkOut,
        Guid? villaId = null) => new()
    {
        Id = Guid.NewGuid(),
        VillaId = villaId ?? VillaId,
        CustomerId = CustomerId,
        CheckIn = checkIn,
        CheckOut = checkOut,
        TotalPrice = 100m,
        Status = status,
        GuestCount = 2
    };

    [Theory]
    [InlineData(12, 15, 14, 11)] // new booking starts inside existing booking
    [InlineData(9, 15, 11, 11)]  // new booking ends inside existing booking
    [InlineData(11, 15, 12, 11)] // new booking fully inside existing booking
    [InlineData(9, 15, 14, 11)]  // new booking covers existing booking
    public async Task HasConfirmedOverlapAsync_OverlappingConfirmedBooking_ReturnsTrue(
        int newInDay, int newInHour, int newOutDay, int newOutHour)
    {
        await using var db = CreateContext();
        db.Bookings.Add(NewBooking(BookingStatus.Confirmed, Utc(10, 15), Utc(13, 11)));
        await db.SaveChangesAsync();

        var repository = new BookingRepository(db);

        var result = await repository.HasConfirmedOverlapAsync(
            VillaId,
            Utc(newInDay, newInHour),
            Utc(newOutDay, newOutHour));

        Assert.True(result);
    }

    [Theory]
    [InlineData(13, 15, 15, 11)] // starts on existing checkout day
    [InlineData(7, 15, 10, 11)]  // ends on existing check-in day
    public async Task HasConfirmedOverlapAsync_BackToBackDates_ReturnsFalse(
        int newInDay, int newInHour, int newOutDay, int newOutHour)
    {
        await using var db = CreateContext();
        db.Bookings.Add(NewBooking(BookingStatus.Confirmed, Utc(10, 15), Utc(13, 11)));
        await db.SaveChangesAsync();

        var repository = new BookingRepository(db);

        var result = await repository.HasConfirmedOverlapAsync(
            VillaId,
            Utc(newInDay, newInHour),
            Utc(newOutDay, newOutHour));

        Assert.False(result);
    }

    [Theory]
    [InlineData(BookingStatus.Pending)]
    [InlineData(BookingStatus.Cancelled)]
    [InlineData(BookingStatus.Rejected)]
    public async Task HasConfirmedOverlapAsync_NonConfirmedBookingsDoNotBlock(BookingStatus status)
    {
        await using var db = CreateContext();
        db.Bookings.Add(NewBooking(status, Utc(10, 15), Utc(13, 11)));
        await db.SaveChangesAsync();

        var repository = new BookingRepository(db);

        var result = await repository.HasConfirmedOverlapAsync(VillaId, Utc(11, 15), Utc(12, 11));

        Assert.False(result);
    }

    [Fact]
    public async Task HasConfirmedOverlapAsync_SameBookingExcluded_ReturnsFalse()
    {
        await using var db = CreateContext();
        var booking = NewBooking(BookingStatus.Confirmed, Utc(10, 15), Utc(13, 11));
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        var repository = new BookingRepository(db);

        Assert.True(await repository.HasConfirmedOverlapAsync(VillaId, booking.CheckIn, booking.CheckOut));
        Assert.False(await repository.HasConfirmedOverlapAsync(VillaId, booking.CheckIn, booking.CheckOut, booking.Id));
    }

    [Fact]
    public async Task HasConfirmedOverlapAsync_OtherVilla_ReturnsFalse()
    {
        await using var db = CreateContext();
        db.Bookings.Add(NewBooking(BookingStatus.Confirmed, Utc(10, 15), Utc(13, 11), OtherVillaId));
        await db.SaveChangesAsync();

        var repository = new BookingRepository(db);

        var result = await repository.HasConfirmedOverlapAsync(VillaId, Utc(10, 15), Utc(13, 11));

        Assert.False(result);
    }
}
