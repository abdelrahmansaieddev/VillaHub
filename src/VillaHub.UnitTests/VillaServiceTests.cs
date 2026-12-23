using Moq;
using VillaHub.Application.Common;
using VillaHub.Application.DTOs.Villas;
using VillaHub.Application.Interfaces;
using VillaHub.Application.Services;
using VillaHub.Application.Validators.Villas;
using VillaHub.Domain.Entities;
using Xunit;

namespace VillaHub.UnitTests;

public class VillaServiceTests
{
    private readonly Mock<IVillaRepository> _villas = new();
    private readonly Mock<IReviewRepository> _reviews = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IFileStorage> _fileStorage = new();

    public VillaServiceTests()
    {
        _unitOfWork
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
    }

    private VillaService CreateService() => new(
        _villas.Object,
        _reviews.Object,
        _unitOfWork.Object,
        _fileStorage.Object,
        new CreateVillaRequestValidator(),
        new UpdateVillaRequestValidator(),
        new VillaSearchQueryValidator());

    private static Villa CreateVilla(Guid ownerId) => new()
    {
        Id = Guid.NewGuid(),
        OwnerId = ownerId,
        Title = "Original Title",
        Description = "Original Description",
        Address = "Original Address",
        City = "Cairo",
        PricePerNight = 100m,
        Bedrooms = 2,
        Bathrooms = 1,
        MaxGuests = 4,
        IsActive = true
    };

    private static UpdateVillaRequest ValidUpdateRequest() => new()
    {
        Title = "Updated Title",
        Description = "Updated Description",
        Address = "Updated Address",
        City = "Giza",
        PricePerNight = 200m,
        Bedrooms = 3,
        Bathrooms = 2,
        MaxGuests = 6,
        AmenityIds = null
    };

    [Fact]
    public async Task UpdateAsync_AnotherOwnersVilla_ReturnsForbiddenAndDoesNotSave()
    {
        var ownerId = Guid.NewGuid();
        var villa = CreateVilla(ownerId);

        _villas.Setup(v => v.GetForUpdateAsync(villa.Id, It.IsAny<CancellationToken>())).ReturnsAsync(villa);

        var result = await CreateService().UpdateAsync(villa.Id, Guid.NewGuid(), "Owner", ValidUpdateRequest());

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.Forbidden, result.Status);
        Assert.Equal("Original Title", villa.Title);
        Assert.Equal(100m, villa.PricePerNight);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_AnotherOwnersVilla_ReturnsForbiddenAndDoesNotSoftDelete()
    {
        var villa = CreateVilla(Guid.NewGuid());

        _villas.Setup(v => v.GetForUpdateAsync(villa.Id, It.IsAny<CancellationToken>())).ReturnsAsync(villa);

        var result = await CreateService().DeleteAsync(villa.Id, Guid.NewGuid(), "Owner");

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.Forbidden, result.Status);
        Assert.True(villa.IsActive);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_CustomerRole_ReturnsForbidden()
    {
        var villa = CreateVilla(Guid.NewGuid());

        var result = await CreateService().UpdateAsync(villa.Id, Guid.NewGuid(), "Customer", ValidUpdateRequest());

        Assert.False(result.IsSuccess);
        Assert.Equal(ResultStatus.Forbidden, result.Status);
        _villas.Verify(v => v.GetForUpdateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_OwnVilla_Updates()
    {
        var ownerId = Guid.NewGuid();
        var villa = CreateVilla(ownerId);

        _villas.Setup(v => v.GetForUpdateAsync(villa.Id, It.IsAny<CancellationToken>())).ReturnsAsync(villa);
        _villas.Setup(v => v.GetByIdAsync(villa.Id, true, It.IsAny<CancellationToken>())).ReturnsAsync(villa);
        _reviews
            .Setup(r => r.GetVillaRatingSummariesAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, VillaRatingSummary>());

        var result = await CreateService().UpdateAsync(villa.Id, ownerId, "Owner", ValidUpdateRequest());

        Assert.True(result.IsSuccess);
        Assert.Equal("Updated Title", villa.Title);
        Assert.Equal(200m, villa.PricePerNight);
        Assert.Equal("Updated Title", result.Data!.Title);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_OwnVilla_SoftDeletes()
    {
        var ownerId = Guid.NewGuid();
        var villa = CreateVilla(ownerId);

        _villas.Setup(v => v.GetForUpdateAsync(villa.Id, It.IsAny<CancellationToken>())).ReturnsAsync(villa);

        var result = await CreateService().DeleteAsync(villa.Id, ownerId, "Owner");

        Assert.True(result.IsSuccess);
        Assert.False(villa.IsActive);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
