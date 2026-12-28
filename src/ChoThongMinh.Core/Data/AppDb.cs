using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ChoThongMinh.Core.Data;

public class AppDb(DbContextOptions<AppDb> options) : DbContext(options)
{
    public DbSet<Market> Markets => Set<Market>();
    public DbSet<User> Users => Set<User>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Stall> Stalls => Set<Stall>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<CatalogProduct> CatalogProducts => Set<CatalogProduct>();
    public DbSet<StallProduct> StallProducts => Set<StallProduct>();
    public DbSet<PriceHistory> PriceHistory => Set<PriceHistory>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<ScaleDevice> ScaleDevices => Set<ScaleDevice>();
    public DbSet<ScaleRelease> ScaleReleases => Set<ScaleRelease>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleItem> SaleItems => Set<SaleItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderPart> OrderParts => Set<OrderPart>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<ProductSample> ProductSamples => Set<ProductSample>();

    class UtcConverter() : ValueConverter<DateTime, DateTime>(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        c.Properties<DateTime>().HaveConversion<UtcConverter>().HavePrecision(6);
        c.Properties<string>().HaveMaxLength(500);
        c.Properties<decimal>().HavePrecision(14, 3);
        c.Properties<Enum>().HaveConversion<int>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        foreach (var fk in b.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys())) fk.DeleteBehavior = DeleteBehavior.Restrict;

        b.Entity<Market>(e => { e.Property(x => x.Code).HasMaxLength(20); e.HasIndex(x => x.Code).IsUnique(); });
        b.Entity<User>(e => { e.Property(x => x.Phone).HasMaxLength(15); e.HasIndex(x => x.Phone).IsUnique(); });
        b.Entity<UserRole>(e =>
        {
            e.HasOne(x => x.User).WithMany(x => x.Roles).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.StallId, x.Role });
        });
        b.Entity<RefreshToken>(e => { e.Property(x => x.TokenHash).HasMaxLength(64); e.HasIndex(x => x.TokenHash).IsUnique(); });
        b.Entity<Stall>(e => { e.Property(x => x.Code).HasMaxLength(20); e.HasIndex(x => new { x.MarketId, x.Code }).IsUnique(); });
        b.Entity<Category>(e => { e.Property(x => x.Name).HasMaxLength(100); e.HasIndex(x => x.Name).IsUnique(); });
        b.Entity<CatalogProduct>(e => { e.Property(x => x.Name).HasMaxLength(150); e.HasIndex(x => x.Name).IsUnique(); e.Property(x => x.SearchText).HasMaxLength(700); });
        b.Entity<StallProduct>(e =>
        {
            e.Property(x => x.SearchText).HasMaxLength(900);
            e.Property(x => x.Version).IsConcurrencyToken();
            e.HasIndex(x => new { x.StallId, x.IsActive });
            e.HasIndex(x => new { x.MarketId, x.CategoryId, x.IsActive });
        });
        b.Entity<PriceHistory>().HasIndex(x => new { x.StallProductId, x.CreatedAt });
        b.Entity<StockMovement>(e =>
        {
            e.HasIndex(x => x.RequestId).IsUnique();
            e.HasIndex(x => new { x.StallProductId, x.CreatedAt });
        });
        b.Entity<Sale>(e =>
        {
            e.HasIndex(x => x.RequestId).IsUnique();
            e.HasIndex(x => new { x.StallId, x.Number }).IsUnique();
            e.HasIndex(x => new { x.StallId, x.CreatedAt });
        });
        b.Entity<Order>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100); e.Property(x => x.Phone).HasMaxLength(15);
            e.HasIndex(x => x.RequestId).IsUnique();
            e.HasIndex(x => new { x.MarketId, x.Number }).IsUnique();
            e.HasIndex(x => new { x.CustomerId, x.CreatedAt });
        });
        b.Entity<OrderPart>(e => { e.HasIndex(x => new { x.OrderId, x.StallId }).IsUnique(); e.HasIndex(x => new { x.StallId, x.Status }); });
        b.Entity<ProductSample>(e => { e.Property(x => x.Model).HasMaxLength(50); e.Property(x => x.Vector).HasMaxLength(4096); e.HasIndex(x => new { x.StallId, x.Model }); });
        b.Entity<ScaleDevice>(e => { e.Property(x => x.KeyHash).HasMaxLength(64); e.HasIndex(x => x.KeyHash).IsUnique(); });
        b.Entity<ScaleRelease>(e => { e.Property(x => x.Version).HasMaxLength(30); e.Property(x => x.Platform).HasMaxLength(30); e.HasIndex(x => new { x.Version, x.Platform }).IsUnique(); });
        b.Entity<AuditLog>(e => { e.Property(x => x.Detail).HasMaxLength(2000); e.HasIndex(x => x.CreatedAt); });
    }
}
