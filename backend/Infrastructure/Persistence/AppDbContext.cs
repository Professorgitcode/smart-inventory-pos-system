using Microsoft.EntityFrameworkCore;
using backend.Domain.Entities;

namespace backend.Infrastructure.Persistence
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<Supplier> Suppliers { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<Currency> Currencies { get; set; }
        public DbSet<ExchangeRate> ExchangeRates { get; set; }

        // ====================================
        // DATABASE MODEL CONFIGURATION
        // ====================================

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ====================================
            // USER CONFIGURATION
            // ====================================

            // Each username must be unique.
            // This prevents two users from having
            // the same login username.
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username)
                .IsUnique();

            // ====================================
            // ORDER CONFIGURATION
            // ====================================

            modelBuilder.Entity<Order>()
                .HasOne(o => o.CashierUser)
                .WithMany(u => u.Orders)
                .HasForeignKey(o => o.CashierUserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Order>()
                .HasMany(o => o.Payments)
                .WithOne(p => p.Order)
                .HasForeignKey(p => p.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            // ====================================
            // HISTORICAL SALE ITEM PROTECTION
            // ====================================

            modelBuilder.Entity<OrderItem>()
                .HasOne(i => i.Product)
                .WithMany(p => p.OrderItems)
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            // ====================================
            // PAYMENT TABLE CONFIGURATION
            // ====================================

            modelBuilder.Entity<Payment>()
                .ToTable("Payment");


            // ====================================
            // PAYMENT ENUM STORAGE
            // ====================================

            modelBuilder.Entity<Payment>()
                .Property(p => p.Provider)
                .HasConversion<string>();

            modelBuilder.Entity<Payment>()
                .Property(p => p.Method)
                .HasConversion<string>();

            modelBuilder.Entity<Payment>()
                .Property(p => p.Status)
                .HasConversion<string>();

            modelBuilder.Entity<Order>()
                .Property(o => o.Status)
                .HasConversion<string>();

            // ====================================
            // PAYMENT REFERENCE INDEXES
            // ====================================

            // Our own payment reference must uniquely identify
            // one payment attempt.
            modelBuilder.Entity<Payment>()
                .HasIndex(p => p.MerchantReference)
                .IsUnique();

            // A provider transaction ID must be unique within
            // its provider namespace.
            modelBuilder.Entity<Payment>()
                .HasIndex(
                    p => new
                    {
                        p.Provider,
                        p.ProviderTransactionId
                    })
                .IsUnique();

            // ====================================
            // CURRENCY CODE CONFIGURATION
            // ====================================

            modelBuilder.Entity<Order>()
                .Property(o => o.CurrencyCode)
                .HasMaxLength(3)
                .IsRequired();

            modelBuilder.Entity<Payment>()
                .Property(p => p.CurrencyCode)
                .HasMaxLength(3)
                .IsRequired();

            // ====================================
            // CURRENCY CONFIGURATION
            // ====================================

            // Currency codes must be unique.
            // This prevents duplicate USD, ZWG, ZAR, etc.
            modelBuilder.Entity<Currency>()
                .HasIndex(c => c.Code)
                .IsUnique();

            // ISO 4217 currency codes use three characters.
            modelBuilder.Entity<Currency>()
                .Property(c => c.Code)
                .HasMaxLength(3)
                .IsRequired();

            // Currency name is required.
            modelBuilder.Entity<Currency>()
                .Property(c => c.Name)
                .IsRequired();

            // Currency symbol is required.
            modelBuilder.Entity<Currency>()
                .Property(c => c.Symbol)
                .IsRequired();

            // ====================================
            // EXCHANGE RATE CONFIGURATION
            // ====================================

            modelBuilder.Entity<ExchangeRate>()
                .Property(rate => rate.BaseCurrencyCode)
                .HasMaxLength(3)
                .IsRequired();

            modelBuilder.Entity<ExchangeRate>()
                .Property(rate => rate.QuoteCurrencyCode)
                .HasMaxLength(3)
                .IsRequired();

            modelBuilder.Entity<ExchangeRate>()
                .Property(rate => rate.Rate)
                .HasPrecision(18, 8);

            modelBuilder.Entity<ExchangeRate>()
                .Property(rate => rate.Source)
                .IsRequired();

            modelBuilder.Entity<ExchangeRate>()
                .HasIndex(
                    rate => new
                    {
                        rate.BaseCurrencyCode,
                        rate.QuoteCurrencyCode,
                        rate.EffectiveAt
                    });
        }
    }
}
