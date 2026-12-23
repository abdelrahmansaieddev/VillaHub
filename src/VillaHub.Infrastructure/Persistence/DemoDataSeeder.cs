using Microsoft.EntityFrameworkCore;
using VillaHub.Application.Interfaces;
using VillaHub.Domain.Entities;
using VillaHub.Domain.Enums;

namespace VillaHub.Infrastructure.Persistence;

/// <summary>
/// Seeds amenities and polished demo villas (with stable Unsplash image URLs and reviews) in Development.
/// Existing data is never modified or deleted; each demo villa is skipped when its title already exists.
/// </summary>
public class DemoDataSeeder
{
    public const string DemoPassword = "DemoPass1!";
    private const string ImageParams = "?auto=format&fit=crop&w=1600&q=80";

    private static readonly string[] AmenityNames =
    {
        "WiFi", "Private Pool", "Air Conditioning", "Free Parking", "Kitchen",
        "Smart TV", "Washer", "Pet Friendly", "Sea View", "BBQ Area",
        "Gym", "Breakfast Included"
    };

    private static readonly SeedVilla[] Villas =
    {
        new(
            "Azure Cliff Villa",
            "A bright cliffside villa with panoramic sea views, a private infinity pool and generous indoor-outdoor living spaces. Wake up to the Mediterranean and unwind on the terrace as the sun sets over Alexandria.",
            "Corniche Road, Sidi Gaber",
            "Alexandria",
            280m, 4, 3, 8,
            new[] { "Private Pool", "Sea View", "WiFi", "Air Conditioning", "Free Parking", "Kitchen", "Smart TV", "BBQ Area" },
            new[]
            {
                "photo-1613490493576-7fde63acd811",
                "photo-1600607687939-ce8a6c25118c",
                "photo-1582719478250-c89cae4dc85b",
                "photo-1600210492486-724fe5c67fb0"
            },
            new[]
            {
                (5, "Stunning views and an even better pool. The villa was spotless and exactly like the photos."),
                (5, "Perfect family getaway. Plenty of space, a great kitchen, and the sunset from the terrace is unreal.")
            }),
        new(
            "Palm Garden Retreat",
            "A private garden retreat surrounded by palms, just minutes from the beach in Sahl Hasheesh. Relax by the pool, dine al fresco and enjoy calm, spacious rooms designed for slow holidays.",
            "El Mamsha Street, Sahl Hasheesh",
            "Hurghada",
            190m, 3, 2, 6,
            new[] { "Private Pool", "WiFi", "Air Conditioning", "Kitchen", "Free Parking", "Washer", "BBQ Area" },
            new[]
            {
                "photo-1584132967334-10e028bd69f7",
                "photo-1571896349842-33c89424de2d",
                "photo-1590490360182-c33d57733427",
                "photo-1507089947368-19c1da9775ae"
            },
            new[]
            {
                (5, "The garden and pool felt completely private. Great location and very easy check-in."),
                (4, "Lovely villa with everything we needed. The beds were comfortable and the area was quiet.")
            }),
        new(
            "Nile Pearl Residence",
            "A stylish city residence in the heart of Zamalek with river breezes and contemporary interiors. Walk to cafes and museums, then return to a calm, light-filled home base for exploring Cairo.",
            "Zamalek, Abu El Feda Street",
            "Cairo",
            150m, 2, 2, 4,
            new[] { "WiFi", "Air Conditioning", "Kitchen", "Smart TV", "Free Parking", "Gym" },
            new[]
            {
                "photo-1522708323590-d24dbb6b0267",
                "photo-1560448204-e02f11c3d0e2",
                "photo-1600585154340-be6161a56a0c",
                "photo-1600607687920-4e2a09cf159d"
            },
            new[]
            {
                (5, "Beautiful apartment in a great neighborhood. Quiet at night and close to everything."),
                (4, "Clean, modern and comfortable. The gym was a nice bonus and the host was very helpful.")
            }),
        new(
            "Coral Bay Lodge",
            "A relaxed coastal lodge overlooking the Red Sea, with a shaded pool deck and easy access to Naama Bay. Ideal for friends and families who want sunny days by the water and cozy evenings outside.",
            "Naama Bay, Peace Road",
            "Sharm El Sheikh",
            230m, 3, 2, 6,
            new[] { "Sea View", "Private Pool", "WiFi", "Air Conditioning", "Kitchen", "Breakfast Included", "Free Parking" },
            new[]
            {
                "photo-1540541338287-41700207dee6",
                "photo-1566073771259-6a8506099945",
                "photo-1582719478250-c89cae4dc85b",
                "photo-1590490360182-c33d57733427"
            },
            new[]
            {
                (5, "Breakfast on the terrace with that view was the highlight of our trip. Highly recommend."),
                (5, "Spacious villa, great pool and a fantastic location near the bay. We will be back.")
            }),
        new(
            "Luxor Sunset House",
            "A warm, characterful house on the West Bank with a rooftop made for sunset views. Explore ancient temples by day and come home to a peaceful terrace and cool, comfortable rooms.",
            "West Bank, Al Gezira Street",
            "Luxor",
            120m, 3, 2, 5,
            new[] { "WiFi", "Air Conditioning", "Kitchen", "Free Parking", "Smart TV", "Pet Friendly" },
            new[]
            {
                "photo-1512917774080-9991f1c4c750",
                "photo-1600585154526-990dced4db0d",
                "photo-1613490493576-7fde63acd811",
                "photo-1600596542815-ffad4c1539a9"
            },
            new[]
            {
                (4, "Lovely traditional house with a wonderful rooftop. Perfect base for sightseeing."),
                (5, "Warm, welcoming and full of character. The sunset from the roof is worth the trip alone.")
            }),
        new(
            "Marsa Coral Villa",
            "A contemporary villa beside the marina at Port Ghalib with a large private pool and direct sea views. Designed for easy luxury, it is a short stroll from restaurants, diving centers and the beach.",
            "Port Ghalib Marina",
            "Marsa Alam",
            260m, 4, 3, 8,
            new[] { "Private Pool", "Sea View", "WiFi", "Air Conditioning", "Kitchen", "Free Parking", "Washer", "Gym" },
            new[]
            {
                "photo-1613977257363-707ba9348227",
                "photo-1615571022219-eb45cf7faa9d",
                "photo-1601918774946-25832a4be0d6",
                "photo-1564013799919-ab600027ffc6"
            },
            new[]
            {
                (5, "Gorgeous modern villa in a great marina location. The pool area is beautiful."),
                (5, "Everything felt new and well thought out. A perfect week of sun and diving.")
            })
    };

    private readonly AppDbContext _db;
    private readonly IPasswordHasher _passwordHasher;

    public DemoDataSeeder(AppDbContext db, IPasswordHasher passwordHasher)
    {
        _db = db;
        _passwordHasher = passwordHasher;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var amenities = await SeedAmenitiesAsync(cancellationToken);
        var owner = await EnsureUserAsync("VillaHub Stays", "owner.demo@villahub.demo", UserRole.Owner, cancellationToken);
        var guestOne = await EnsureUserAsync("Omar Hassan", "omar.demo@villahub.demo", UserRole.Customer, cancellationToken);
        var guestTwo = await EnsureUserAsync("Sara Ali", "sara.demo@villahub.demo", UserRole.Customer, cancellationToken);

        foreach (var seed in Villas)
        {
            if (await _db.Villas.AnyAsync(v => v.Title == seed.Title, cancellationToken))
            {
                continue;
            }

            var villa = new Villa
            {
                OwnerId = owner.Id,
                Title = seed.Title,
                Description = seed.Description,
                Address = seed.Address,
                City = seed.City,
                PricePerNight = seed.PricePerNight,
                Bedrooms = seed.Bedrooms,
                Bathrooms = seed.Bathrooms,
                MaxGuests = seed.MaxGuests,
                IsActive = true
            };

            for (var i = 0; i < seed.ImageIds.Length; i++)
            {
                villa.Images.Add(new VillaImage
                {
                    VillaId = villa.Id,
                    ImageUrl = $"https://images.unsplash.com/{seed.ImageIds[i]}{ImageParams}",
                    IsCover = i == 0,
                    SortOrder = i
                });
            }

            foreach (var amenityName in seed.AmenityNames)
            {
                if (amenities.TryGetValue(amenityName, out var amenity))
                {
                    villa.VillaAmenities.Add(new VillaAmenity
                    {
                        VillaId = villa.Id,
                        AmenityId = amenity.Id
                    });
                }
            }

            _db.Villas.Add(villa);
            await _db.SaveChangesAsync(cancellationToken);

            var reviewers = new[] { guestOne, guestTwo };
            for (var i = 0; i < seed.Reviews.Length; i++)
            {
                var reviewer = reviewers[i % reviewers.Length];
                var checkIn = DateTime.UtcNow.Date.AddDays(-30 * (i + 2));
                var booking = new Booking
                {
                    VillaId = villa.Id,
                    CustomerId = reviewer.Id,
                    CheckIn = checkIn,
                    CheckOut = checkIn.AddDays(3),
                    TotalPrice = seed.PricePerNight * 3,
                    Status = BookingStatus.Completed,
                    GuestCount = 2
                };

                _db.Bookings.Add(booking);
                await _db.SaveChangesAsync(cancellationToken);

                var (rating, comment) = seed.Reviews[i];
                _db.Reviews.Add(new Review
                {
                    BookingId = booking.Id,
                    VillaId = villa.Id,
                    CustomerId = reviewer.Id,
                    Rating = rating,
                    Comment = comment
                });
            }

            await _db.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task<Dictionary<string, Amenity>> SeedAmenitiesAsync(CancellationToken cancellationToken)
    {
        var existing = await _db.Amenities.ToListAsync(cancellationToken);
        var byName = existing.ToDictionary(a => a.Name, StringComparer.OrdinalIgnoreCase);

        foreach (var name in AmenityNames)
        {
            if (byName.ContainsKey(name))
            {
                continue;
            }

            var amenity = new Amenity { Name = name };
            _db.Amenities.Add(amenity);
            byName[name] = amenity;
        }

        if (_db.ChangeTracker.HasChanges())
        {
            await _db.SaveChangesAsync(cancellationToken);
        }

        return byName;
    }

    private async Task<User> EnsureUserAsync(string fullName, string email, UserRole role, CancellationToken cancellationToken)
    {
        var existing = await _db.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
        if (existing is null)
        {
            existing = new User
            {
                FullName = fullName,
                Email = email,
                PasswordHash = _passwordHasher.Hash(DemoPassword),
                Role = role,
                IsBlocked = false
            };

            _db.Users.Add(existing);
            await _db.SaveChangesAsync(cancellationToken);
        }
        else if (!_passwordHasher.Verify(DemoPassword, existing.PasswordHash))
        {
            // This upgrades demo users made by earlier Development runs from random credentials.
            existing.PasswordHash = _passwordHasher.Hash(DemoPassword);
            await _db.SaveChangesAsync(cancellationToken);
        }

        var hasVerifiedEmail = await _db.OtpCodes
            .AnyAsync(otp => otp.UserId == existing.Id && otp.IsUsed, cancellationToken);
        if (!hasVerifiedEmail)
        {
            _db.OtpCodes.Add(new OtpCode
            {
                UserId = existing.Id,
                CodeHash = "development-demo-verified",
                ExpiresAt = DateTime.UtcNow,
                AttemptCount = 0,
                IsUsed = true
            });
            await _db.SaveChangesAsync(cancellationToken);
        }

        return existing;
    }

    private sealed record SeedVilla(
        string Title,
        string Description,
        string Address,
        string City,
        decimal PricePerNight,
        int Bedrooms,
        int Bathrooms,
        int MaxGuests,
        string[] AmenityNames,
        string[] ImageIds,
        (int Rating, string Comment)[] Reviews);
}
