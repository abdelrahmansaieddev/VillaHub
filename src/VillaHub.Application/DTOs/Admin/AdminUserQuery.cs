using VillaHub.Domain.Enums;

namespace VillaHub.Application.DTOs.Admin;

public class AdminUserQuery
{
    public string? Search { get; set; }
    public UserRole? Role { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
