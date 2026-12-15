using Microsoft.EntityFrameworkCore;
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

namespace RacheliOstPhoto.Infrastructure.Persistence;

/// <summary>
/// The EF Core context. Commands reach it through repositories and <see cref="IUnitOfWork"/>; queries reach it
/// through the read-only <see cref="IAppDbContext"/> view, whose properties are no-tracking.
/// </summary>
public sealed class AppDbContext : DbContext, IAppDbContext, IUnitOfWork
{
    private readonly IClock _clock;

    public AppDbContext(DbContextOptions<AppDbContext> options, IClock clock)
        : base(options)
    {
        _clock = clock;
    }

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Photo> Photos => Set<Photo>();

    public DbSet<Package> Packages => Set<Package>();

    public DbSet<PackageFeature> PackageFeatures => Set<PackageFeature>();

    public DbSet<BookingRequest> BookingRequests => Set<BookingRequest>();

    public DbSet<Testimonial> Testimonials => Set<Testimonial>();

    public DbSet<FaqItem> FaqItems => Set<FaqItem>();

    public DbSet<SiteSettings> SiteSettings => Set<SiteSettings>();

    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();

    public DbSet<ClientLogEntry> ClientLogEntries => Set<ClientLogEntry>();

    IQueryable<Category> IAppDbContext.Categories => Categories.AsNoTracking();

    IQueryable<Photo> IAppDbContext.Photos => Photos.AsNoTracking();

    IQueryable<Package> IAppDbContext.Packages => Packages.AsNoTracking();

    IQueryable<PackageFeature> IAppDbContext.PackageFeatures => PackageFeatures.AsNoTracking();

    IQueryable<BookingRequest> IAppDbContext.BookingRequests => BookingRequests.AsNoTracking();

    IQueryable<Testimonial> IAppDbContext.Testimonials => Testimonials.AsNoTracking();

    IQueryable<FaqItem> IAppDbContext.FaqItems => FaqItems.AsNoTracking();

    IQueryable<SiteSettings> IAppDbContext.SiteSettings => SiteSettings.AsNoTracking();

    IQueryable<AdminUser> IAppDbContext.AdminUsers => AdminUsers.AsNoTracking();

    IQueryable<ClientLogEntry> IAppDbContext.ClientLogEntries => ClientLogEntries.AsNoTracking();

    /// <summary>Stamps <c>CreatedAt</c> and <c>UpdatedAt</c> from the injected clock, then saves.</summary>
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;

        foreach (var entry in ChangeTracker.Entries<Entity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Property(e => e.CreatedAt).CurrentValue = now;
                entry.Property(e => e.UpdatedAt).CurrentValue = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(e => e.UpdatedAt).CurrentValue = now;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Ids are created in the domain (Entity.Id, GUID v7), never by EF or the database. Left at EF's default
        // "generated on add", a new child met through a navigation, such as a PackageFeature after
        // Package.ReplaceFeatures, would be tracked as an existing row because its key is already set, and the
        // save would fail with a concurrency exception. The column itself does not change, so no migration is needed.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes().Where(type => type.ClrType.IsAssignableTo(typeof(Entity))).ToList())
        {
            modelBuilder.Entity(entityType.ClrType).Property(nameof(Entity.Id)).ValueGeneratedNever();
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();

        // Enums are stored as their names so the database stays readable and reorderable.
        configurationBuilder.Properties<BookingStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<FaqSection>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<Language>().HaveConversion<string>().HaveMaxLength(5);
        configurationBuilder.Properties<ClientLogLevel>().HaveConversion<string>().HaveMaxLength(20);
    }
}
