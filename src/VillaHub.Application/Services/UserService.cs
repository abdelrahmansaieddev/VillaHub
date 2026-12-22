using FluentValidation;
using VillaHub.Application.Common;
using VillaHub.Application.DTOs.Users;
using VillaHub.Application.Interfaces;
using VillaHub.Application.Mappings;

namespace VillaHub.Application.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<UpdateProfileRequest> _updateProfileValidator;

    public UserService(
        IUserRepository users,
        IUnitOfWork unitOfWork,
        IValidator<UpdateProfileRequest> updateProfileValidator)
    {
        _users = users;
        _unitOfWork = unitOfWork;
        _updateProfileValidator = updateProfileValidator;
    }

    public async Task<Result<UserDto>> GetMeAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _users.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return Result<UserDto>.Failure(ResultStatus.NotFound, "User not found.");
        }

        return Result<UserDto>.Success(user.ToDto());
    }

    public async Task<Result<UserDto>> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken = default)
    {
        var validation = await _updateProfileValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<UserDto>.Validation(validation.Errors.Select(e => e.ErrorMessage));
        }

        var user = await _users.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return Result<UserDto>.Failure(ResultStatus.NotFound, "User not found.");
        }

        user.FullName = request.FullName.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<UserDto>.Success(user.ToDto(), "Profile updated successfully.");
    }
}
