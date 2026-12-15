using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Domain.Admin;
using RacheliOstPhoto.Domain.BookingRequests;
using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.ClientLogs;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Faq;
using RacheliOstPhoto.Domain.Packages;
using RacheliOstPhoto.Domain.Photos;
using RacheliOstPhoto.Domain.SiteSettings;
using RacheliOstPhoto.Domain.Testimonials;
using RacheliOstPhoto.Infrastructure.Email;
using RacheliOstPhoto.Infrastructure.Media;
using RacheliOstPhoto.Infrastructure.Options;
using RacheliOstPhoto.Infrastructure.Persistence;
using RacheliOstPhoto.Infrastructure.Persistence.Repositories;
using RacheliOstPhoto.Infrastructure.Security;
using RacheliOstPhoto.Infrastructure.Seeding;
using RacheliOstPhoto.Infrastructure.Time;

namespace RacheliOstPhoto.Infrastructure;

/// <summary>Registers every Infrastructure implementation. The Api calls this once; nothing else knows these types.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // Options: bound from configuration and validated when the host starts, so a bad setting fails fast.
        services.AddOptions<SeedOptions>()
            .BindConfiguration(SeedOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<MediaOptions>()
            .BindConfiguration(MediaOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Persistence: one SQLite file, created on first run.
        var connectionString = configuration.GetConnectionString("Default") ?? "Data Source=app.db";
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>());
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<AppDbContext>());

        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IPhotoRepository, PhotoRepository>();
        services.AddScoped<IPackageRepository, PackageRepository>();
        services.AddScoped<IBookingRequestRepository, BookingRequestRepository>();
        services.AddScoped<ITestimonialRepository, TestimonialRepository>();
        services.AddScoped<IFaqItemRepository, FaqItemRepository>();
        services.AddScoped<ISiteSettingsRepository, SiteSettingsRepository>();
        services.AddScoped<IAdminUserRepository, AdminUserRepository>();
        services.AddScoped<IClientLogRepository, ClientLogRepository>();

        // Cross-cutting services declared by Application.
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordHasher, PasswordHasherAdapter>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IMediaStorage, LocalMediaStorage>();
        services.AddSingleton<IImageProcessor, SkiaSharpProcessor>();
        services.AddSingleton<IEmailSender, LoggingEmailSender>();

        services.AddScoped<DatabaseSeeder>();

        return services;
    }
}
