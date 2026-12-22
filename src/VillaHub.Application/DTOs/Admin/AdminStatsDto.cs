namespace VillaHub.Application.DTOs.Admin;

public class AdminStatsDto
{
    public int TotalUsers { get; set; }
    public int TotalVillas { get; set; }
    public int TotalBookings { get; set; }
    public Dictionary<string, int> BookingsByStatus { get; set; } = new();
    public decimal TotalRevenue { get; set; }
}
