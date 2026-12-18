using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace TuneCartASP.Models;

public class InstrumentInputModel
{
    public int Id { get; set; }

    [Required, StringLength(256)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(128)]
    public string Brand { get; set; } = string.Empty;

    [Required, StringLength(128)]
    public string Category { get; set; } = string.Empty;

    [StringLength(2048)]
    public string? Description { get; set; }

    [Range(typeof(decimal), "0.01", "999999999.99")]
    public decimal Price { get; set; }

    [Range(typeof(decimal), "0.01", "999999999.99")]
    public decimal? OriginalPrice { get; set; }

    [Range(0, 100)]
    public int DiscountPercent { get; set; }

    [Required, RegularExpression("^(SaleOnly|RentOnly|SaleAndRent)$")]
    public string ListingMode { get; set; } = InstrumentListingModes.SaleOnly;

    [Range(typeof(decimal), "0.01", "999999999.99")]
    public decimal? DailyRentalRate { get; set; }

    [StringLength(256)]
    public string? WarrantyInfo { get; set; } = "1 Year Local Store Warranty";

    [Range(0, int.MaxValue)]
    public int StockQuantity { get; set; }

    [StringLength(512)]
    public string ImagePath { get; set; } = "/images/placeholder-instrument.svg";

    [Display(Name = "Main image")]
    public IFormFile? MainImage { get; set; }

    [Display(Name = "Angle images")]
    public List<IFormFile>? AngleImages { get; set; }
}

public class StudioRoomInputModel
{
    public int Id { get; set; }

    [Required, StringLength(256)]
    public string Name { get; set; } = string.Empty;

    [StringLength(2048)]
    public string? Description { get; set; }

    [Range(typeof(decimal), "0.01", "999999999.99")]
    public decimal HourlyRate { get; set; }

    [StringLength(512)]
    public string ImagePath { get; set; } = "/images/studio1.jpg";

    public IFormFile? ImageFile { get; set; }
}

public class CreateManagedUserInputModel
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(256)]
    public string FullName { get; set; } = string.Empty;

    [Required, MinLength(8), DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = "Staff";
}

public class ManagedUserViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = "Customer";
    public bool IsLockedOut { get; set; }
}

public class ManageUsersViewModel
{
    public CreateManagedUserInputModel NewUser { get; set; } = new();
    public IReadOnlyList<ManagedUserViewModel> Users { get; set; } = [];
    public IReadOnlyList<string> Roles { get; set; } = ["SystemAdmin", "Manager", "Staff", "Customer"];
}

public class UserRoleViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string Role { get; set; } = "Customer";
    public bool IsLockedOut { get; set; }
    public bool EmailConfirmed { get; set; }
    public DateTime? CreatedAt { get; set; }
}

public class AdminDashboardViewModel
{
    public int TotalAccounts { get; set; }
    public int AuditEventsToday { get; set; }
    public int TotalInstruments { get; set; }
    public int ActiveBookingsAndRentals { get; set; }
    public int CompletedSalesCount { get; set; }
    public decimal CompletedSalesRevenue { get; set; }
    public string UserComparison { get; set; } = string.Empty;
    public string InstrumentComparison { get; set; } = string.Empty;
    public string BookingComparison { get; set; } = string.Empty;
    public string SalesComparison { get; set; } = string.Empty;
    public IReadOnlyList<AuditLog> AuditLogs { get; set; } = [];
    public string? SearchQuery { get; set; }
    public string ModuleFilter { get; set; } = "All";
    public string PeriodFilter { get; set; } = "All time";
    public string StatusFilter { get; set; } = "All statuses";
    public string CheckedAt { get; set; } = string.Empty;
    public double StorageUsedGb { get; set; }
    public double StorageTotalGb { get; set; }
    public double StorageFreeGb { get; set; }
    public double MediaStorageMb { get; set; }
    public double DatabaseLatencyMs { get; set; }
    public int ErrorsLast24Hours { get; set; }
    public int ErrorsLast7Days { get; set; }
}

public class ManagerDashboardViewModel
{
    public decimal TotalInstrumentRevenue { get; set; }
    public int ActiveUpcomingStudioBookings { get; set; }
    public int PendingActiveReservations { get; set; }
    public int LowStockAlerts { get; set; }
    public IReadOnlyList<string> RevenueLabels { get; set; } = [];
    public IReadOnlyList<decimal> InstrumentRevenue { get; set; } = [];
    public IReadOnlyList<decimal> StudioRevenue { get; set; } = [];
    public IReadOnlyList<string> InventoryCategoryLabels { get; set; } = [];
    public IReadOnlyList<int> InventoryCategoryStock { get; set; } = [];
}

public class AuditTrailViewModel
{
    public string? Module { get; set; }
    public IReadOnlyList<string> Modules { get; set; } = [];
    public IReadOnlyList<AuditLog> Entries { get; set; } = [];
    public string? Search { get; set; }
    public string? User { get; set; }
    public string TimeRange { get; set; } = "All time";
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int TotalCount { get; set; }
}

public class AdminHistoricalRecordsViewModel
{
    public string RecordType { get; set; } = "All";
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public string? Search { get; set; }
    public IReadOnlyList<SalesTransaction> Sales { get; set; } = [];
    public IReadOnlyList<InstrumentReservation> Reservations { get; set; } = [];
    public IReadOnlyList<StudioBooking> StudioBookings { get; set; } = [];
}

public class AdminReportsViewModel
{
    public decimal TotalSales { get; set; }
    public decimal SalesThisMonth { get; set; }
    public int CompletedSalesCount { get; set; }
    public int ReservationCount { get; set; }
    public int StudioBookingCount { get; set; }
    public IReadOnlyList<SalesTransaction> RecentSales { get; set; } = [];
}

public class AccountBookingsViewModel
{
    public string UserFullName { get; set; } = "TuneCart Customer";
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public IReadOnlyList<SalesTransaction> Sales { get; set; } = [];
    public IReadOnlyList<StudioBooking> StudioBookings { get; set; } = [];
    public IReadOnlyList<InstrumentReservation> InstrumentReservations { get; set; } = [];
    public IReadOnlyList<SavedInstrument> SavedInstruments { get; set; } = [];
    public IReadOnlyList<SavedStudio> SavedStudios { get; set; } = [];
}

public class ProfileDetailsViewModel
{
    [Required]
    [StringLength(256, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Phone]
    [StringLength(32)]
    public string? PhoneNumber { get; set; }

    public string Email { get; set; } = string.Empty;
}
