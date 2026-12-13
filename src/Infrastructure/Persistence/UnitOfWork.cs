using TravelCleanArch.Application.Abstractions.Company;
using TravelCleanArch.Application.Abstractions.Master;
using TravelCleanArch.Application.Abstractions.Persistence;
using TravelCleanArch.Application.Abstractions.Travel;
using TravelCleanArch.Infrastructure.Services;

namespace TravelCleanArch.Infrastructure.Persistence;

public sealed class UnitOfWork(AppDbContext dbContext) : IUnitOfWork
{
    public IReviewService ReviewService => new ReviewService(dbContext);

    public IBlogPostService BlogPostService => new BlogPostService(dbContext);

    public IPrivacyPolicyService PrivacyPolicyService => new PrivacyPolicyService(dbContext);
    public IAboutUsService AboutUsService => new AboutUsService(dbContext);
    public IPackageBookingService PackageBookingService => new PackageBookingService(dbContext);
    public IBannerService BannerService => new BannerService(dbContext);
    public IMasterFaqService MasterFaqService => new MasterFaqService(dbContext);

    public ITrekkingService TrekkingService => new TrekkingService(dbContext);
    public ITrekkingTypeService TrekkingTypeService => new TrekkingTypeService(dbContext);

    public IServiceTypeService ServiceTypeService => new ServiceTypeService(dbContext);
    public IServiceRegionService ServiceRegionService => new ServiceRegionService(dbContext);
    public IKailashService KailashService => new KailashService(dbContext);

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
        => dbContext.SaveChangesAsync(ct);
}
