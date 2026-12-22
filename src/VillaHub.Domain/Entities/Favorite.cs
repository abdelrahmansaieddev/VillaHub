using VillaHub.Domain.Common;

namespace VillaHub.Domain.Entities;

public class Favorite : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid VillaId { get; set; }

    public User User { get; set; } = null!;
    public Villa Villa { get; set; } = null!;
}
