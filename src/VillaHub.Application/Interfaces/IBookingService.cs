using VillaHub.Application.Common;
using VillaHub.Application.DTOs.Bookings;

namespace VillaHub.Application.Interfaces;

public interface IBookingService
{
    Task<Result<BookingDto>> CreateAsync(Guid userId, string role, CreateBookingRequest request, CancellationToken cancellationToken = default);
    Task<Result<PagedResult<BookingDto>>> GetMyAsync(Guid userId, string role, BookingQuery query, CancellationToken cancellationToken = default);
    Task<Result<PagedResult<BookingDto>>> GetOwnerAsync(Guid userId, string role, BookingQuery query, CancellationToken cancellationToken = default);
    Task<Result<BookingDto>> GetByIdAsync(Guid id, Guid userId, string role, CancellationToken cancellationToken = default);
    Task<Result<BookingDto>> ConfirmAsync(Guid id, Guid userId, string role, CancellationToken cancellationToken = default);
    Task<Result<BookingDto>> RejectAsync(Guid id, Guid userId, string role, CancellationToken cancellationToken = default);
    Task<Result<BookingDto>> CancelAsync(Guid id, Guid userId, string role, CancellationToken cancellationToken = default);
}
