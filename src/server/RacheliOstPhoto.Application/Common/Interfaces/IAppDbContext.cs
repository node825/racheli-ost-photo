using RacheliOstPhoto.Domain.Admin;
using RacheliOstPhoto.Domain.BookingRequests;
using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.ClientLogs;
using RacheliOstPhoto.Domain.Faq;
using RacheliOstPhoto.Domain.Packages;
using RacheliOstPhoto.Domain.Photos;
using RacheliOstPhoto.Domain.Testimonials;

namespace RacheliOstPhoto.Application.Common.Interfaces;

/// <summary>
/// Read-only view of the database for query handlers. Each property is a no-tracking <see cref="IQueryable{T}"/>
/// that query handlers read; commands never use it and go through repositories and <see cref="Domain.Common.IUnitOfWork"/>.
/// </summary>
public interface IAppDbContext
{
    IQueryable<Category> Categories { get; }

    IQueryable<Photo> Photos { get; }

    IQueryable<Package> Packages { get; }

    IQueryable<PackageFeature> PackageFeatures { get; }

    IQueryable<BookingRequest> BookingRequests { get; }

    IQueryable<Testimonial> Testimonials { get; }

    IQueryable<FaqItem> FaqItems { get; }

    IQueryable<Domain.SiteSettings.SiteSettings> SiteSettings { get; }

    IQueryable<AdminUser> AdminUsers { get; }

    IQueryable<ClientLogEntry> ClientLogEntries { get; }
}
