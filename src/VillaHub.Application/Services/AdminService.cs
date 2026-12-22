using FluentValidation;
using VillaHub.Application.Common;
using VillaHub.Application.DTOs.Admin;
using VillaHub.Application.DTOs.Bookings;
using VillaHub.Application.DTOs.Users;
using VillaHub.Application.Interfaces;
using VillaHub.Application.Mappings;
using VillaHub.Domain.Enums;

namespace VillaHub.Application.Services;

public class AdminService : IAdminService
{
    private readonly IUserRepository _users;
    private readonly IVillaRepository _villas;
    private readonly IBookingRepository _bookings;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<AdminUserQuery> _userQueryValidator;
    private readonly IValidator<BookingQuery> _bookingQueryValidator;

    public AdminService(
        IUserRepository users,
        IVillaRepository villas,
        IBookingRepository bookings,
        IUnitOfWork unitOfWork,
        IValidator<AdminUserQuery> userQueryValidator,
        IValidator<BookingQuery> bookingQueryValidator)
    {
        _users = users;
        _villas = villas;
        _bookings = bookings;
        _unitOfWork = unitOfWork;
        _userQueryValidator = userQueryValidator;
        _bookingQueryValidator = bookingQueryValidator;
    }

    public async Task<Result<PagedResult<UserDto>>> GetUsersAsync(
        string role,
        AdminUserQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!IsAdmin(role))
        {
            return Result<PagedResult<UserDto>>.Failure(ResultStatus.Forbidden, "Only Admins can manage users.");
        }

        var validation = await _userQueryValidator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<PagedResult<UserDto>>.Validation(validation.Errors.Select(e => e.ErrorMessage));
        }

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize > 50 ? 50 : query.PageSize;
        var (items, totalCount) = await _users.SearchAsync(query.Search, query.Role, page, pageSize, cancellationToken);

        return Result<PagedResult<UserDto>>.Success(new PagedResult<UserDto>
        {
            Items = items.Select(u => u.ToDto()).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize)
        });
    }

    public async Task<Result<UserDto>> BlockUserAsync(Guid id, string role, CancellationToken cancellationToken = default)
    {
        if (!IsAdmin(role))
        {
            return Result<UserDto>.Failure(ResultStatus.Forbidden, "Only Admins can block users.");
        }

        var user = await _users.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return Result<UserDto>.Failure(ResultStatus.NotFound, "User not found.");
        }

        user.IsBlocked = true;
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<UserDto>.Success(user.ToDto(), "User blocked successfully.");
    }

    public async Task<Result<UserDto>> UnblockUserAsync(Guid id, string role, CancellationToken cancellationToken = default)
    {
        if (!IsAdmin(role))
        {
            return Result<UserDto>.Failure(ResultStatus.Forbidden, "Only Admins can unblock users.");
        }

        var user = await _users.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return Result<UserDto>.Failure(ResultStatus.NotFound, "User not found.");
        }

        user.IsBlocked = false;
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<UserDto>.Success(user.ToDto(), "User unblocked successfully.");
    }

    public async Task<Result<PagedResult<BookingDto>>> GetBookingsAsync(
        string role,
        BookingQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!IsAdmin(role))
        {
            return Result<PagedResult<BookingDto>>.Failure(ResultStatus.Forbidden, "Only Admins can view all bookings.");
        }

        var validation = await _bookingQueryValidator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<PagedResult<BookingDto>>.Validation(validation.Errors.Select(e => e.ErrorMessage));
        }

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize > 50 ? 50 : query.PageSize;
        var (items, totalCount) = await _bookings.GetAllAsync(query.Status, page, pageSize, cancellationToken);

        return Result<PagedResult<BookingDto>>.Success(new PagedResult<BookingDto>
        {
            Items = items.Select(b => b.ToDto()).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize)
        });
    }

    public async Task<Result<AdminStatsDto>> GetStatsAsync(string role, CancellationToken cancellationToken = default)
    {
        if (!IsAdmin(role))
        {
            return Result<AdminStatsDto>.Failure(ResultStatus.Forbidden, "Only Admins can view statistics.");
        }

        var totalUsers = await _users.CountAsync(cancellationToken);
        var totalVillas = await _villas.CountAsync(cancellationToken);
        var counts = await _bookings.CountByStatusAsync(cancellationToken);
        var revenue = await _bookings.GetTotalRevenueAsync(cancellationToken);

        var bookingsByStatus = Enum.GetValues<BookingStatus>()
            .ToDictionary(status => status.ToString(), status => counts.TryGetValue(status, out var count) ? count : 0);

        return Result<AdminStatsDto>.Success(new AdminStatsDto
        {
            TotalUsers = totalUsers,
            TotalVillas = totalVillas,
            TotalBookings = bookingsByStatus.Values.Sum(),
            BookingsByStatus = bookingsByStatus,
            TotalRevenue = revenue
        });
    }

    private static bool IsAdmin(string role) => role.Equals("Admin", StringComparison.OrdinalIgnoreCase);
}
