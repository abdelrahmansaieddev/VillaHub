using Microsoft.EntityFrameworkCore;
using VillaHub.Application.Interfaces;
using VillaHub.Domain.Entities;
using VillaHub.Domain.Enums;

namespace VillaHub.Infrastructure.Persistence.Repositories;

public class BookingRepository : IBookingRepository
{
    private readonly AppDbContext _db;

    public BookingRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<Booking?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Bookings
            .Include(b => b.Villa)
            .Include(b => b.Customer)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public Task<Booking?> GetDetailAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Bookings
            .AsNoTracking()
            .Include(b => b.Villa)
            .Include(b => b.Customer)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<Booking> Items, int TotalCount)> GetByCustomerAsync(
        Guid customerId,
        BookingStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Bookings
            .AsNoTracking()
            .Include(b => b.Villa)
            .Include(b => b.Customer)
            .Where(b => b.CustomerId == customerId);

        if (status.HasValue)
        {
            query = query.Where(b => b.Status == status.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(b => b.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<(IReadOnlyList<Booking> Items, int TotalCount)> GetByOwnerAsync(
        Guid ownerId,
        BookingStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Bookings
            .AsNoTracking()
            .Include(b => b.Villa)
            .Include(b => b.Customer)
            .Where(b => b.Villa.OwnerId == ownerId);

        if (status.HasValue)
        {
            query = query.Where(b => b.Status == status.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(b => b.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task<bool> HasConfirmedOverlapAsync(
        Guid villaId,
        DateTime checkIn,
        DateTime checkOut,
        Guid? excludeBookingId = null,
        CancellationToken cancellationToken = default) =>
        _db.Bookings.AnyAsync(b =>
            b.VillaId == villaId &&
            b.Status == BookingStatus.Confirmed &&
            (!excludeBookingId.HasValue || b.Id != excludeBookingId.Value) &&
            b.CheckIn < checkOut &&
            b.CheckOut > checkIn,
            cancellationToken);

    public async Task<(IReadOnlyList<Booking> Items, int TotalCount)> GetAllAsync(
        BookingStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Bookings
            .AsNoTracking()
            .Include(b => b.Villa)
            .Include(b => b.Customer)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(b => b.Status == status.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(b => b.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<IReadOnlyDictionary<BookingStatus, int>> CountByStatusAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.Bookings
            .AsNoTracking()
            .GroupBy(b => b.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(r => r.Status, r => r.Count);
    }

    public async Task<decimal> GetTotalRevenueAsync(CancellationToken cancellationToken = default) =>
        await _db.Bookings
            .AsNoTracking()
            .Where(b => b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Completed)
            .SumAsync(b => (decimal?)b.TotalPrice, cancellationToken) ?? 0m;

    public async Task AddAsync(Booking booking, CancellationToken cancellationToken = default) =>
        await _db.Bookings.AddAsync(booking, cancellationToken);
}
