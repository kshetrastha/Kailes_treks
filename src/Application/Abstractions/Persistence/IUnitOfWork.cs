using TravelCleanArch.Application.Abstractions.Company;
using TravelCleanArch.Application.Abstractions.Master;
using TravelCleanArch.Application.Abstractions.Travel;

namespace TravelCleanArch.Application.Abstractions.Persistence;

public interface IUnitOfWork
{
    IReviewService ReviewService { get; }
    IBlogPostService BlogPostService { get; }
    IPrivacyPolicyService PrivacyPolicyService { get; }
    IAboutUsService AboutUsService { get; }
    IPackageBookingService PackageBookingService { get; }
    IBannerService BannerService { get; }
    IMasterFaqService MasterFaqService { get; }
    ITrekkingService TrekkingService { get; }
    ITrekkingTypeService TrekkingTypeService { get; }
    IServiceTypeService ServiceTypeService { get; }
    IServiceRegionService ServiceRegionService { get; }
    IKailashService KailashService { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
