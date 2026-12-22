using VillaHub.Domain.Entities;
using VillaHub.Domain.Enums;

namespace VillaHub.Application.Interfaces;

public interface IBookingRepository
{
    Task<Booking?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Booking?> GetDetailAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Booking> Items, int TotalCount)> GetByCustomerAsync(Guid customerId, BookingStatus? status, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Booking> Items, int TotalCount)> GetByOwnerAsync(Guid ownerId, BookingStatus? status, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<bool> HasConfirmedOverlapAsync(Guid villaId, DateTime checkIn, DateTime checkOut, Guid? excludeBookingId = null, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Booking> Items, int TotalCount)> GetAllAsync(BookingStatus? status, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<BookingStatus, int>> CountByStatusAsync(CancellationToken cancellationToken = default);
    Task<decimal> GetTotalRevenueAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Booking booking, CancellationToken cancellationToken = default);
}
