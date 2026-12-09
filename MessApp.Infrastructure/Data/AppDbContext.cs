using MessApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MessApp.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Member> Members => Set<Member>();
    public DbSet<User> Users => Set<User>();
    public DbSet<MessMonth> MessMonths => Set<MessMonth>();
    public DbSet<Meal> Meals => Set<Meal>();
    public DbSet<Bazar> Bazars => Set<Bazar>();
    public DbSet<Deposit> Deposits => Set<Deposit>();
    public DbSet<ExtraCost> ExtraCosts => Set<ExtraCost>();
    public DbSet<MemberMonthSummary> MemberMonthSummaries => Set<MemberMonthSummary>();
    public DbSet<MealRequest> MealRequests => Set<MealRequest>();
    public DbSet<DevicePushToken> DevicePushTokens => Set<DevicePushToken>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // Member
        b.Entity<Member>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Phone).HasMaxLength(20);
        });

        // User: unique phone
        b.Entity<User>(e =>
        {
            e.HasIndex(x => x.Phone).IsUnique();
            e.Property(x => x.Phone).HasMaxLength(20).IsRequired();
            e.HasOne(x => x.Member).WithMany().HasForeignKey(x => x.MemberId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        // One row per (Year, Month)
        b.Entity<MessMonth>(e => e.HasIndex(x => new { x.Year, x.Month }).IsUnique());

        // Meal: one entry per member per day
        b.Entity<Meal>(e =>
        {
            e.Property(x => x.Count).HasPrecision(5, 2);
            e.HasIndex(x => new { x.MemberId, x.Date }).IsUnique();
            e.HasOne(x => x.MessMonth).WithMany(m => m.Meals).HasForeignKey(x => x.MessMonthId);
            e.HasOne(x => x.Member).WithMany().HasForeignKey(x => x.MemberId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // Bazar: many entries per day allowed
        b.Entity<Bazar>(e =>
        {
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.Note).HasMaxLength(300);
            e.Property(x => x.ReceiptFileName).HasMaxLength(100);
            e.HasIndex(x => new { x.MessMonthId, x.Date });
            e.HasOne(x => x.MessMonth).WithMany(m => m.Bazars).HasForeignKey(x => x.MessMonthId);
            e.HasOne(x => x.BoughtBy).WithMany().HasForeignKey(x => x.BoughtByMemberId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<MealRequest>(e =>
        {
            e.Property(x => x.Count).HasPrecision(5, 2);
            e.Property(x => x.Note).HasMaxLength(300);
            e.Property(x => x.ReviewNote).HasMaxLength(300);
            e.HasIndex(x => new { x.MemberId, x.Date, x.Status });
            e.HasOne(x => x.MessMonth).WithMany().HasForeignKey(x => x.MessMonthId);
            e.HasOne(x => x.Member).WithMany().HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ReviewedByUser).WithMany().HasForeignKey(x => x.ReviewedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<DevicePushToken>(e =>
        {
            e.HasIndex(x => x.Token).IsUnique();
            e.Property(x => x.Token).HasMaxLength(512).IsRequired();
            e.Property(x => x.Platform).HasMaxLength(20).IsRequired();
            e.HasOne(x => x.Member).WithMany().HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Cascade);
        });

        // Deposit
        b.Entity<Deposit>(e =>
        {
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.Note).HasMaxLength(300);
            e.HasOne(x => x.MessMonth).WithMany(m => m.Deposits).HasForeignKey(x => x.MessMonthId);
            e.HasOne(x => x.Member).WithMany().HasForeignKey(x => x.MemberId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ExtraCost (Khala, rent, wifi ...)
        b.Entity<ExtraCost>(e =>
        {
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.Note).HasMaxLength(300);
            e.HasOne(x => x.MessMonth).WithMany(m => m.ExtraCosts).HasForeignKey(x => x.MessMonthId);
        });

        // Summary: one row per member per month
        b.Entity<MemberMonthSummary>(e =>
        {
            e.HasIndex(x => new { x.MessMonthId, x.MemberId }).IsUnique();
            e.Property(x => x.TotalMeals).HasPrecision(8, 2);
            e.Property(x => x.MealRate).HasPrecision(18, 4);
            e.Property(x => x.MealCost).HasPrecision(18, 2);
            e.Property(x => x.TotalDeposit).HasPrecision(18, 2);
            e.Property(x => x.SharedCost).HasPrecision(18, 2);
            e.Property(x => x.GiveTake).HasPrecision(18, 2);
            e.Property(x => x.FinalBalance).HasPrecision(18, 2);
            e.HasOne(x => x.MessMonth).WithMany().HasForeignKey(x => x.MessMonthId);
            e.HasOne(x => x.Member).WithMany().HasForeignKey(x => x.MemberId)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
