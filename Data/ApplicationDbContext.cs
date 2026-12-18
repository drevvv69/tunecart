using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TuneCartASP.Models;

namespace TuneCartASP.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Instrument> Instruments => Set<Instrument>();
        public DbSet<InstrumentReview> InstrumentReviews => Set<InstrumentReview>();
        public DbSet<InstrumentReservation> InstrumentReservations => Set<InstrumentReservation>();
        public DbSet<SalesTransaction> SalesTransactions => Set<SalesTransaction>();
        public DbSet<SalesItem> SalesItems => Set<SalesItem>();
        public DbSet<StudioRoom> StudioRooms => Set<StudioRoom>();
        public DbSet<StudioBooking> StudioBookings => Set<StudioBooking>();
        public DbSet<SavedStudio> SavedStudios => Set<SavedStudio>();
        public DbSet<CartItem> CartItems => Set<CartItem>();
        public DbSet<SavedInstrument> SavedInstruments => Set<SavedInstrument>();
        public DbSet<Voucher> Vouchers => Set<Voucher>();
        public DbSet<UserVoucher> UserVouchers => Set<UserVoucher>();
        public DbSet<AuditLog> AuditLogs { get; set; } = null!;
        public DbSet<UserNotification> UserNotifications => Set<UserNotification>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ApplicationUser>().ToTable("users");
            builder.Entity<IdentityRole>().ToTable("roles");
            builder.Entity<IdentityUserRole<string>>().ToTable("user_roles");
            builder.Entity<IdentityUserClaim<string>>().ToTable("user_claims");
            builder.Entity<IdentityUserLogin<string>>().ToTable("user_logins");
            builder.Entity<IdentityUserToken<string>>().ToTable("user_tokens");
            builder.Entity<IdentityRoleClaim<string>>().ToTable("role_claims");

            builder.Entity<Instrument>().ToTable("instruments");
            builder.Entity<InstrumentReservation>().ToTable("instrument_reservations");
            builder.Entity<InstrumentReview>().ToTable("instrument_reviews");
            builder.Entity<StudioRoom>().ToTable("studio_rooms");
            builder.Entity<StudioBooking>().ToTable("studio_bookings");
            builder.Entity<SavedStudio>().ToTable("saved_studios");
            builder.Entity<SalesTransaction>().ToTable("sales_transactions");
            builder.Entity<SalesItem>().ToTable("sales_items");
            builder.Entity<AuditLog>().ToTable("audit_logs");
            builder.Entity<UserNotification>().ToTable("notifications");
            builder.Entity<CartItem>().ToTable("cart_items");
            builder.Entity<SavedInstrument>().ToTable("saved_instruments");
            builder.Entity<Voucher>().ToTable("vouchers");
            builder.Entity<UserVoucher>().ToTable("user_vouchers");

            // Prevent silent decimal truncation in MySQL
            builder.Entity<Instrument>().Property(i => i.Price).HasColumnType("decimal(18,2)");
            builder.Entity<Instrument>().Property(i => i.OriginalPrice).HasColumnType("decimal(18,2)");
            builder.Entity<Instrument>().Property(i => i.DailyRentalRate).HasColumnType("decimal(18,2)");
            builder.Entity<Instrument>().Property(i => i.DiscountPercent).HasDefaultValue(0);
            builder.Entity<Instrument>()
                .Property(i => i.ListingMode)
                .HasMaxLength(20)
                .HasDefaultValue(InstrumentListingModes.SaleAndRent);
            builder.Entity<Instrument>()
                .Property(i => i.WarrantyInfo)
                .HasMaxLength(256);
            builder.Entity<Instrument>()
                .Property(i => i.ImageUrl)
                .IsRequired();
            builder.Entity<Instrument>()
                .Property(i => i.SecondaryImagesJson)
                .IsRequired();
            builder.Entity<InstrumentReview>()
                .HasOne(review => review.Instrument)
                .WithMany(instrument => instrument.Reviews)
                .HasForeignKey(review => review.InstrumentId)
                .OnDelete(DeleteBehavior.Cascade);
            builder.Entity<InstrumentReview>()
                .HasIndex(review => new { review.InstrumentId, review.CreatedAt });
            builder.Entity<InstrumentReview>()
                .Property(review => review.ProductQuality)
                .HasMaxLength(32);
            builder.Entity<InstrumentReview>()
                .Property(review => review.ValueForMoney)
                .HasMaxLength(32);
            builder.Entity<IdentityUserLogin<string>>()
                .Property(login => login.LoginProvider)
                .HasMaxLength(128);
            builder.Entity<IdentityUserLogin<string>>()
                .Property(login => login.ProviderKey)
                .HasMaxLength(128);
            builder.Entity<IdentityUserToken<string>>()
                .Property(token => token.LoginProvider)
                .HasMaxLength(128);
            builder.Entity<IdentityUserToken<string>>()
                .Property(token => token.Name)
                .HasMaxLength(128);
            builder.Entity<ApplicationUser>()
                .Property(user => user.LockoutEnd)
                .HasColumnType("datetime");
            builder.Entity<SalesTransaction>().Property(s => s.TotalAmount).HasColumnType("decimal(18,2)");
            builder.Entity<SalesTransaction>().Property(s => s.ProtectionAmount).HasColumnType("decimal(18,2)");
            builder.Entity<SalesTransaction>().Property(s => s.ShippingAmount).HasColumnType("decimal(18,2)");
            builder.Entity<SalesItem>().Property(si => si.UnitPrice).HasColumnType("decimal(18,2)");
            builder.Entity<StudioRoom>().Property(r => r.HourlyRate).HasColumnType("decimal(18,2)");
            builder.Entity<StudioBooking>().Property(b => b.TotalFee).HasColumnType("decimal(18,2)");
            builder.Entity<SavedStudio>()
                .HasIndex(saved => new { saved.CustomerId, saved.StudioRoomId })
                .IsUnique();
            builder.Entity<SavedStudio>()
                .HasOne(saved => saved.StudioRoom)
                .WithMany()
                .HasForeignKey(saved => saved.StudioRoomId)
                .OnDelete(DeleteBehavior.Cascade);
            builder.Entity<CartItem>().Property(item => item.UnitPriceAtAdd).HasColumnType("decimal(18,2)");
            builder.Entity<CartItem>()
                .HasIndex(item => new { item.UserId, item.InstrumentId })
                .IsUnique();
            builder.Entity<CartItem>()
                .HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(item => item.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            builder.Entity<CartItem>()
                .HasOne(item => item.Instrument)
                .WithMany()
                .HasForeignKey(item => item.InstrumentId)
                .OnDelete(DeleteBehavior.Cascade);
            builder.Entity<SavedInstrument>()
                .HasIndex(item => new { item.UserId, item.InstrumentId })
                .IsUnique();
            builder.Entity<SavedInstrument>()
                .HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(item => item.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            builder.Entity<SavedInstrument>()
                .HasOne(item => item.Instrument)
                .WithMany()
                .HasForeignKey(item => item.InstrumentId)
                .OnDelete(DeleteBehavior.Cascade);
            builder.Entity<Voucher>().Property(voucher => voucher.DiscountValue).HasColumnType("decimal(18,2)");
            builder.Entity<Voucher>().Property(voucher => voucher.MinimumSpend).HasColumnType("decimal(18,2)");
            builder.Entity<Voucher>().Property(voucher => voucher.MaximumDiscount).HasColumnType("decimal(18,2)");
            builder.Entity<Voucher>().HasIndex(voucher => voucher.Code).IsUnique();
            builder.Entity<UserVoucher>()
                .HasIndex(userVoucher => new { userVoucher.UserId, userVoucher.VoucherId })
                .IsUnique();
            builder.Entity<UserVoucher>()
                .HasIndex(userVoucher => userVoucher.SalesTransactionId)
                .IsUnique();
            builder.Entity<UserVoucher>()
                .HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(userVoucher => userVoucher.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            builder.Entity<UserVoucher>()
                .HasOne(userVoucher => userVoucher.Voucher)
                .WithMany(voucher => voucher.UserVouchers)
                .HasForeignKey(userVoucher => userVoucher.VoucherId)
                .OnDelete(DeleteBehavior.Cascade);
            builder.Entity<UserVoucher>()
                .HasOne(userVoucher => userVoucher.SalesTransaction)
                .WithMany(sale => sale.VoucherRedemptions)
                .HasForeignKey(userVoucher => userVoucher.SalesTransactionId)
                .OnDelete(DeleteBehavior.SetNull);
            builder.Entity<SalesTransaction>().Property(sale => sale.VoucherDiscount).HasColumnType("decimal(18,2)");
            builder.Entity<InstrumentReservation>().Property(reservation => reservation.TotalFee).HasColumnType("decimal(18,2)");
            builder.Entity<UserNotification>()
                .HasIndex(notification => new
                {
                    notification.UserId,
                    notification.IsRead,
                    notification.CreatedAt
                });
            builder.Entity<UserNotification>()
                .HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(notification => notification.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }

        public override async Task<int> SaveChangesAsync(
            bool acceptAllChangesOnSuccess,
            CancellationToken cancellationToken = default)
        {
            await NotificationAuditEventHandler.AddNotificationsAsync(this, cancellationToken);
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
    }
}