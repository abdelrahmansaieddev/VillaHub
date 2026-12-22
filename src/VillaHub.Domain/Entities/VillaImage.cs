using VillaHub.Domain.Common;

namespace VillaHub.Domain.Entities;

public class VillaImage : BaseEntity
{
    public Guid VillaId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public bool IsCover { get; set; }
    public int SortOrder { get; set; }

    public Villa Villa { get; set; } = null!;
}
