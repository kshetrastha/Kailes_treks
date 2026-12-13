using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TravelCleanArch.Application.Abstractions.Identity;
using TravelCleanArch.Application.Abstractions.Persistence;
using TravelCleanArch.Infrastructure.Identity;
using TravelCleanArch.Infrastructure.Persistence;
using TravelCleanArch.Infrastructure.Persistence.Repositories;
using TravelCleanArch.Infrastructure.Seeding;
using TravelCleanArch.Infrastructure.Services;
using TravelCleanArch.Application.Abstractions.Travel;
using TravelCleanArch.Application.Abstractions.Company;
using TravelCleanArch.Application.Abstractions.Master;

namespace TravelCleanArch.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<AppDbContext>(opts =>
        {
            var cs = config.GetConnectionString("DefaultConnection");
            opts.UseNpgsql(cs);
        });

        services.AddIdentity<AppUser, AppRole>(options =>
        {
            options.User.RequireUniqueEmail = false;
            options.Password.RequireDigit = true;
            options.Password.RequiredLength = 8;
            options.Password.RequireNonAlphanumeric = false;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

        services.AddScoped<IInteractiveAuthService, InteractiveAuthService>();
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ITrekkingService, TrekkingService>();
        services.AddScoped<ITrekkingTypeService, TrekkingTypeService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<IBlogPostService, BlogPostService>();
        services.AddScoped<IPrivacyPolicyService, PrivacyPolicyService>();
        services.AddScoped<IAboutUsService, AboutUsService>();
        services.AddScoped<IPackageBookingService, PackageBookingService>();
        services.AddHttpClient<IIpGeolocationService, IpGeolocationService>();
        services.AddScoped<IServiceTypeService, ServiceTypeService>();
        services.AddScoped<IServiceRegionService, ServiceRegionService>();
        services.AddScoped<IKailashService, KailashService>();
        services.AddScoped<IdentitySeeder>();

        return services;
    }
}
