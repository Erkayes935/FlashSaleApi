using FlashSale.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlashSale.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<FlashSaleEvent> FlashSaleEvents => Set<FlashSaleEvent>();
    public DbSet<FlashSaleItem> FlashSaleItems => Set<FlashSaleItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.FullName).HasMaxLength(150).IsRequired();
            entity.Property(u => u.Email).HasMaxLength(150).IsRequired();
        });

        modelBuilder.Entity<FlashSaleEvent>(entity =>
        {
            entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
            entity.HasMany(e => e.Items)
                  .WithOne(i => i.FlashSaleEvent)
                  .HasForeignKey(i => i.FlashSaleEventId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<FlashSaleItem>(entity =>
        {
            entity.Property(i => i.ProductName).HasMaxLength(200).IsRequired();
            entity.Property(i => i.OriginalPrice).HasPrecision(18, 2);
            entity.Property(i => i.FlashSalePrice).HasPrecision(18, 2);

            // Menggunakan Xmin sebagai token konkurensi untuk menghindari masalah race condition saat update stok
            entity.Property<uint>("xmin").IsRowVersion();


            // Lapisan pengaman database agar stok tidak pernah negatif
            entity.ToTable(t => t.HasCheckConstraint("CK_FlashSaleItem_AvailableStock_NonNegative", "\"AvailableStock\" >= 0"));
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasIndex(o => o.OrderNumber).IsUnique();
            entity.Property(o => o.OrderNumber).HasMaxLength(50).IsRequired();
            entity.Property(o => o.TotalAmount).HasPrecision(18, 2);

            entity.HasOne(o => o.User)
                  .WithMany(u => u.Orders)
                  .HasForeignKey(o => o.UserId);

            entity.HasOne(o => o.PaymentTransaction)
                  .WithOne(p => p.Order)
                  .HasForeignKey<PaymentTransaction>(p => p.OrderId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.Property(oi => oi.UnitPrice).HasPrecision(18, 2);
        });

        modelBuilder.Entity<PaymentTransaction>(entity =>
        {
            entity.HasIndex(p => p.OrderId).IsUnique();
            entity.Property(p => p.GrossAmount).HasPrecision(18, 2);
            entity.Property(p => p.MidtransTransactionId).HasMaxLength(100);
            entity.Property(p => p.PaymentType).HasMaxLength(50);
            entity.Property(p => p.SignatureKey).HasMaxLength(256);
        });
    }
}
