using Microsoft.EntityFrameworkCore;
using VillaHub.Application.Interfaces;
using VillaHub.Domain.Entities;

namespace VillaHub.Infrastructure.Persistence.Repositories;

public class OtpCodeRepository : IOtpCodeRepository
{
    private readonly AppDbContext _db;

    public OtpCodeRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<OtpCode?> GetLatestActiveAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _db.OtpCodes
            .Where(o => o.UserId == userId && !o.IsUsed)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task AddAsync(OtpCode otpCode, CancellationToken cancellationToken = default) =>
        await _db.OtpCodes.AddAsync(otpCode, cancellationToken);

    public async Task InvalidateActiveAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var activeCodes = await _db.OtpCodes
            .Where(o => o.UserId == userId && !o.IsUsed)
            .ToListAsync(cancellationToken);

        foreach (var code in activeCodes)
        {
            code.IsUsed = true;
        }
    }

    public Task<bool> HasVerifiedOtpAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _db.OtpCodes.AnyAsync(o => o.UserId == userId && o.IsUsed, cancellationToken);
}
