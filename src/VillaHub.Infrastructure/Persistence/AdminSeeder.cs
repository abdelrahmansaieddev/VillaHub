using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VillaHub.Application.Common.Settings;
using VillaHub.Application.Interfaces;
using VillaHub.Domain.Entities;
using VillaHub.Domain.Enums;

namespace VillaHub.Infrastructure.Persistence;

public class AdminSeeder
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly AdminSettings _settings;

    public AdminSeeder(AppDbContext db, IPasswordHasher passwordHasher, IOptions<AdminSettings> options)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _settings = options.Value;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_settings.Email) || string.IsNullOrWhiteSpace(_settings.Password))
        {
            return;
        }

        if (IsPlaceholder(_settings.Email) || IsPlaceholder(_settings.Password))
        {
            return;
        }

        var email = _settings.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email, cancellationToken))
        {
            return;
        }

        _db.Users.Add(new User
        {
            FullName = "VillaHub Admin",
            Email = email,
            PasswordHash = _passwordHasher.Hash(_settings.Password),
            Role = UserRole.Admin,
            IsBlocked = false
        });

        await _db.SaveChangesAsync(cancellationToken);
    }

    private static bool IsPlaceholder(string value) =>
        value.Contains("REPLACE", StringComparison.OrdinalIgnoreCase)
        || value.Contains("CHANGE_ME", StringComparison.OrdinalIgnoreCase)
        || value.Contains("YOUR_", StringComparison.OrdinalIgnoreCase);
}
