using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TravelAgency.Web.Models;

namespace TravelAgency.Web.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<TravelPackage> TravelPackages { get; set; }
    public DbSet<PackageDepartureOption> PackageDepartureOptions { get; set; }
    public DbSet<DiscountRule> DiscountRules { get; set; }
    public DbSet<Booking> Bookings { get; set; }
    public DbSet<WaitingListEntry> WaitingListEntries { get; set; }
    public DbSet<PaymentAttempt> PaymentAttempts { get; set; }
    public DbSet<TripReview> TripReviews { get; set; }
    public DbSet<ServiceReview> ServiceReviews { get; set; }
    public DbSet<EmailLog> EmailLogs { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // TravelPackage configuration
        builder.Entity<TravelPackage>(entity =>
        {
            entity.HasIndex(e => e.Destination);
            entity.HasIndex(e => e.Country);
            entity.HasIndex(e => e.PackageType);
            entity.HasIndex(e => e.IsVisible);
            entity.Property(e => e.RowVersion).IsRowVersion();
        });

        // PackageDepartureOption configuration
        builder.Entity<PackageDepartureOption>(entity =>
        {
            entity.HasOne(e => e.TravelPackage)
                .WithMany(p => p.DepartureOptions)
                .HasForeignKey(e => e.TravelPackageId)
                .OnDelete(DeleteBehavior.Cascade);

            // Reservation for waiting list user (optional relationship)
            entity.HasOne(e => e.ReservedForUser)
                .WithMany()
                .HasForeignKey(e => e.ReservedForUserId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            entity.HasIndex(e => new { e.TravelPackageId, e.StartDate });
            entity.Property(e => e.RowVersion).IsRowVersion();
        });

        // DiscountRule configuration
        builder.Entity<DiscountRule>(entity =>
        {
            entity.HasOne(e => e.TravelPackage)
                .WithMany(p => p.DiscountRules)
                .HasForeignKey(e => e.TravelPackageId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => new { e.TravelPackageId, e.StartDate, e.EndDate });
        });

        // Booking configuration
        builder.Entity<Booking>(entity =>
        {
            entity.HasOne(e => e.User)
                .WithMany(u => u.Bookings)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.DepartureOption)
                .WithMany(d => d.Bookings)
                .HasForeignKey(e => e.PackageDepartureOptionId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => new { e.UserId, e.Status });
            entity.HasIndex(e => e.PackageDepartureOptionId);
            entity.Property(e => e.RowVersion).IsRowVersion();
        });

        // WaitingListEntry configuration
        builder.Entity<WaitingListEntry>(entity =>
        {
            entity.HasOne(e => e.User)
                .WithMany(u => u.WaitingListEntries)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.DepartureOption)
                .WithMany(d => d.WaitingListEntries)
                .HasForeignKey(e => e.PackageDepartureOptionId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => new { e.PackageDepartureOptionId, e.Position });
            entity.HasIndex(e => new { e.UserId, e.Status });
        });

        // PaymentAttempt configuration
        builder.Entity<PaymentAttempt>(entity =>
        {
            entity.HasOne(e => e.Booking)
                .WithMany(b => b.PaymentAttempts)
                .HasForeignKey(e => e.BookingId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.ProviderReferenceId);
        });

        // TripReview configuration
        builder.Entity<TripReview>(entity =>
        {
            entity.HasOne(e => e.User)
                .WithMany(u => u.TripReviews)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.TravelPackage)
                .WithMany(p => p.Reviews)
                .HasForeignKey(e => e.TravelPackageId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => new { e.TravelPackageId, e.IsApproved });
        });

        // ServiceReview configuration
        builder.Entity<ServiceReview>(entity =>
        {
            entity.HasOne(e => e.User)
                .WithMany(u => u.ServiceReviews)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => new { e.IsApproved, e.IsFeatured });
        });

        // EmailLog configuration
        builder.Entity<EmailLog>(entity =>
        {
            entity.HasIndex(e => e.IsSent);
            entity.HasIndex(e => e.CreatedAt);
        });
    }
}
