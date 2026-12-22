using VillaHub.Domain.Common;

namespace VillaHub.Domain.Entities;

public class OtpCode : BaseEntity
{
    public Guid UserId { get; set; }
    public string CodeHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public int AttemptCount { get; set; }
    public bool IsUsed { get; set; }

    public User User { get; set; } = null!;
}
