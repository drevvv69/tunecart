using System.Text.Json;
using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuneCartASP.Data;
using TuneCartASP.Models;

namespace TuneCartASP.Controllers;

[Authorize(Policy = "ManagementAccess")]
public class ManagerController : Controller
{
    private const long MaxImageSize = 5 * 1024 * 1024;
    private static readonly HashSet<string> AllowedImageExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _environment;

    public ManagerController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IWebHostEnvironment environment)
    {
        _context = context;
        _userManager = userManager;
        _environment = environment;
    }

    [HttpGet]
    public async Task<IActionResult> Dashboard()
    {
        var currentMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
        var firstMonth = currentMonth.AddMonths(-11);

        var instrumentRevenueRows = await _context.SalesTransactions
            .AsNoTracking()
            .Where(sale => sale.TransactionDate >= firstMonth && sale.TransactionDate < currentMonth.AddMonths(1))
            .Select(sale => new { sale.TransactionDate, sale.TotalAmount })
            .ToListAsync();
        var studioRevenueRows = await _context.StudioBookings
            .AsNoTracking()
            .Where(booking => booking.Status == "Completed"
                && booking.BookingDate >= firstMonth
                && booking.BookingDate < currentMonth.AddMonths(1))
            .Select(booking => new { booking.BookingDate, booking.TotalFee })
            .ToListAsync();

        var instrumentRevenueByMonth = instrumentRevenueRows
            .GroupBy(sale => (sale.TransactionDate.Year, sale.TransactionDate.Month))
            .ToDictionary(group => group.Key, group => group.Sum(sale => sale.TotalAmount));
        var studioRevenueByMonth = studioRevenueRows
            .GroupBy(booking => (booking.BookingDate.Year, booking.BookingDate.Month))
            .ToDictionary(group => group.Key, group => group.Sum(booking => booking.TotalFee));
        var monthStarts = Enumerable.Range(0, 12)
            .Select(offset => firstMonth.AddMonths(offset))
            .ToList();
        var inventoryByCategory = await _context.Instruments
            .AsNoTracking()
            .GroupBy(instrument => instrument.Category)
            .Select(group => new
            {
                Category = group.Key,
                StockQuantity = group.Sum(instrument => instrument.StockQuantity)
            })
            .OrderBy(item => item.Category)
            .ToListAsync();

        var model = new ManagerDashboardViewModel
        {
            TotalInstrumentRevenue = await _context.SalesTransactions
                .SumAsync(sale => (decimal?)sale.TotalAmount) ?? 0m,
            ActiveUpcomingStudioBookings = await _context.StudioBookings.CountAsync(booking =>
                (booking.Status == "Pending" || booking.Status == "Confirmed")
                && booking.BookingDate >= DateTime.Today),
            PendingActiveReservations = await _context.InstrumentReservations.CountAsync(reservation =>
                reservation.Status == "Pending" || reservation.Status == "Approved"),
            LowStockAlerts = await _context.Instruments.CountAsync(instrument => instrument.StockQuantity <= 2),
            RevenueLabels = monthStarts.Select(month => month.ToString("MMM yy", CultureInfo.InvariantCulture)).ToList(),
            InstrumentRevenue = monthStarts
                .Select(month => instrumentRevenueByMonth.GetValueOrDefault((month.Year, month.Month)))
                .ToList(),
            StudioRevenue = monthStarts
                .Select(month => studioRevenueByMonth.GetValueOrDefault((month.Year, month.Month)))
                .ToList(),
            InventoryCategoryLabels = inventoryByCategory
                .Select(item => string.IsNullOrWhiteSpace(item.Category) ? "Other" : item.Category)
                .ToList(),
            InventoryCategoryStock = inventoryByCategory.Select(item => item.StockQuantity).ToList()
        };
        return View("~/Views/Manager/Dashboard.cshtml", model);
    }

    [HttpGet]
    public async Task<IActionResult> ManageInventory()
    {
        var instruments = await _context.Instruments.AsNoTracking().OrderBy(item => item.Name).ToListAsync();
        return View("~/Views/Admin/ManageInventory.cshtml", instruments);
    }

    [HttpGet("/Manager/Inventory")]
    public Task<IActionResult> Inventory() => ManageInventory();

    [HttpGet]
    public async Task<IActionResult> CreateInstrument()
    {
        await SetInstrumentImagePathsAsync();
        return View("~/Views/Admin/CreateInstrument.cshtml", new InstrumentInputModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateInstrument(InstrumentInputModel model)
    {
        NormalizeInstrumentCategory(model);
        ValidateImages(model);
        ValidateInstrumentListing(model);
        await ValidateInstrumentImagePathAsync(model.ImagePath);
        await ValidateUniqueMainImageAsync(model.MainImage);
        if (!ModelState.IsValid)
        {
            await SetInstrumentImagePathsAsync();
            return View("~/Views/Admin/CreateInstrument.cshtml", model);
        }

        var savedImages = new List<string>();
        var mainImage = model.MainImage is { Length: > 0 }
            ? await SaveImageAsync(model.MainImage, savedImages)
            : model.ImagePath;
        var angleImages = await SaveAngleImagesAsync(model.AngleImages, savedImages);

        var instrument = new Instrument
        {
            Name = model.Name.Trim(),
            Brand = model.Brand.Trim(),
            Category = model.Category,
            Description = model.Description?.Trim(),
            Price = model.Price,
            OriginalPrice = model.OriginalPrice,
            DiscountPercent = model.DiscountPercent,
            ListingMode = model.ListingMode,
            DailyRentalRate = model.DailyRentalRate,
            WarrantyInfo = model.WarrantyInfo?.Trim(),
            StockQuantity = model.StockQuantity,
            ImageUrl = mainImage,
            SecondaryImagesJson = JsonSerializer.Serialize(angleImages)
        };
        _context.Instruments.Add(instrument);
        await AddAuditLogAsync("Inventory", "CREATE", $"Created instrument '{instrument.Name}'.");
        await SaveChangesAndCleanupAsync(savedImages);

        TempData["Success"] = "Instrument created.";
        return RedirectToAction(nameof(ManageInventory));
    }

    [HttpGet]
    public async Task<IActionResult> EditInstrument(int id)
    {
        var instrument = await _context.Instruments.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id);
        if (instrument is null)
        {
            return NotFound();
        }

        await SetCurrentInstrumentImagesAsync(instrument);
        return View("~/Views/Admin/EditInstrument.cshtml", ToInputModel(instrument));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditInstrument(int id, InstrumentInputModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var instrument = await _context.Instruments.FirstOrDefaultAsync(item => item.Id == id);
        if (instrument is null)
        {
            return NotFound();
        }

        ValidateImages(model);
        NormalizeInstrumentCategory(model);
        ValidateInstrumentListing(model);
        await ValidateInstrumentImagePathAsync(model.ImagePath, instrument.ImageUrl);
        await ValidateUniqueMainImageAsync(model.MainImage, id);
        if (!ModelState.IsValid)
        {
            await SetCurrentInstrumentImagesAsync(instrument);
            return View("~/Views/Admin/EditInstrument.cshtml", model);
        }

        var oldImage = instrument.ImageUrl;
        var oldAngleImages = DeserializeImages(instrument.SecondaryImagesJson);
        var savedImages = new List<string>();
        if (model.MainImage is { Length: > 0 })
        {
            instrument.ImageUrl = await SaveImageAsync(model.MainImage, savedImages);
        }
        else
        {
            instrument.ImageUrl = model.ImagePath;
        }

        var newAngleImages = model.AngleImages?.Where(image => image.Length > 0).ToList();
        if (newAngleImages is { Count: > 0 })
        {
            instrument.SecondaryImagesJson = JsonSerializer.Serialize(
                await SaveAngleImagesAsync(newAngleImages, savedImages));
        }

        instrument.Name = model.Name.Trim();
        instrument.Brand = model.Brand.Trim();
        instrument.Category = model.Category;
        instrument.Description = model.Description?.Trim();
        instrument.Price = model.Price;
        instrument.OriginalPrice = model.OriginalPrice;
        instrument.DiscountPercent = model.DiscountPercent;
        instrument.ListingMode = model.ListingMode;
        instrument.DailyRentalRate = model.DailyRentalRate;
        instrument.WarrantyInfo = model.WarrantyInfo?.Trim();
        instrument.StockQuantity = model.StockQuantity;

        await AddAuditLogAsync("Inventory", "UPDATE", $"Updated instrument '{instrument.Name}' (ID {instrument.Id}).");
        await SaveChangesAndCleanupAsync(savedImages);
        if (model.MainImage is { Length: > 0 })
        {
            DeleteStoredImage(oldImage);
        }
        if (newAngleImages is { Count: > 0 })
        {
            foreach (var image in oldAngleImages)
            {
                DeleteStoredImage(image);
            }
        }

        TempData["Success"] = "Instrument updated.";
        return RedirectToAction(nameof(ManageInventory));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteInstrument(int id)
    {
        var instrument = await _context.Instruments.FirstOrDefaultAsync(item => item.Id == id);
        if (instrument is null)
        {
            return NotFound();
        }

        if (await _context.SalesItems.AnyAsync(item => item.InstrumentId == id)
            || await _context.InstrumentReservations.AnyAsync(item => item.InstrumentId == id))
        {
            TempData["Error"] = "This instrument has sales or reservation history and cannot be deleted.";
            return RedirectToAction(nameof(ManageInventory));
        }

        var mainImage = instrument.ImageUrl;
        var angleImages = DeserializeImages(instrument.SecondaryImagesJson);
        _context.Instruments.Remove(instrument);
        await AddAuditLogAsync("Inventory", "DELETE", $"Deleted instrument '{instrument.Name}' (ID {id}).");
        await _context.SaveChangesAsync();
        DeleteStoredImage(mainImage);
        foreach (var image in angleImages)
        {
            DeleteStoredImage(image);
        }

        TempData["Success"] = "Instrument deleted.";
        return RedirectToAction(nameof(ManageInventory));
    }

    [HttpGet]
    public async Task<IActionResult> ManageStudioRooms()
    {
        var rooms = await _context.StudioRooms.AsNoTracking().OrderBy(room => room.Name).ToListAsync();
        ViewData["UpcomingStudioSessions"] = await _context.StudioBookings
            .AsNoTracking()
            .CountAsync(booking =>
                (booking.Status == "Pending" || booking.Status == "Confirmed")
                && booking.BookingDate >= DateTime.Today);
        return View("~/Views/Admin/ManageStudioRooms.cshtml", rooms);
    }

    [HttpGet("/Manager/StudioRooms")]
    public Task<IActionResult> StudioRooms() => ManageStudioRooms();

    [HttpGet]
    public IActionResult CreateStudioRoom()
    {
        return View("~/Views/Admin/CreateStudioRoom.cshtml", new StudioRoomInputModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateStudioRoom(StudioRoomInputModel model)
    {
        await ValidateStudioRoomImageAsync(model, null);
        if (!ModelState.IsValid)
        {
            return View("~/Views/Admin/CreateStudioRoom.cshtml", model);
        }

        var uploadedImagePath = model.ImageFile is { Length: > 0 }
            ? await SaveStudioImageAsync(model.ImageFile)
            : null;
        var room = new StudioRoom
        {
            Name = model.Name.Trim(),
            Description = model.Description?.Trim(),
            HourlyRate = model.HourlyRate,
            ImagePath = uploadedImagePath ?? model.ImagePath
        };
        _context.StudioRooms.Add(room);
        await AddAuditLogAsync("Studio", "CREATE", $"Created studio room '{room.Name}'.");
        var saved = false;
        try
        {
            await _context.SaveChangesAsync();
            saved = true;
        }
        finally
        {
            if (!saved && uploadedImagePath is not null)
            {
                DeleteStoredStudioImage(uploadedImagePath);
            }
        }

        TempData["Success"] = "Studio room created.";
        return RedirectToAction(nameof(ManageStudioRooms));
    }

    [HttpGet]
    public async Task<IActionResult> EditStudioRoom(int id)
    {
        var room = await _context.StudioRooms.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id);
        if (room is null)
        {
            return NotFound();
        }

        return View("~/Views/Admin/EditStudioRoom.cshtml", new StudioRoomInputModel
        {
            Id = room.Id,
            Name = room.Name,
            Description = room.Description,
            HourlyRate = room.HourlyRate,
            ImagePath = room.ImagePath ?? StudioImageCatalog.PrimaryImagePaths[
                (room.Id - 1) % StudioImageCatalog.PrimaryImagePaths.Count]
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditStudioRoom(int id, StudioRoomInputModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var room = await _context.StudioRooms.FirstOrDefaultAsync(item => item.Id == id);
        if (room is null)
        {
            return NotFound();
        }
        await ValidateStudioRoomImageAsync(model, room.ImagePath);
        if (!ModelState.IsValid)
        {
            return View("~/Views/Admin/EditStudioRoom.cshtml", model);
        }

        var oldImagePath = room.ImagePath;
        var uploadedImagePath = model.ImageFile is { Length: > 0 }
            ? await SaveStudioImageAsync(model.ImageFile)
            : null;
        room.Name = model.Name.Trim();
        room.Description = model.Description?.Trim();
        room.HourlyRate = model.HourlyRate;
        room.ImagePath = uploadedImagePath ?? model.ImagePath;
        await AddAuditLogAsync("Studio", "UPDATE", $"Updated studio room '{room.Name}' (ID {id}).");
        var saved = false;
        try
        {
            await _context.SaveChangesAsync();
            saved = true;
        }
        finally
        {
            if (!saved && uploadedImagePath is not null)
            {
                DeleteStoredStudioImage(uploadedImagePath);
            }
        }
        if (!string.Equals(oldImagePath, room.ImagePath, StringComparison.Ordinal))
        {
            DeleteStoredStudioImage(oldImagePath);
        }

        TempData["Success"] = "Studio room updated.";
        return RedirectToAction(nameof(ManageStudioRooms));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteStudioRoom(int id)
    {
        var room = await _context.StudioRooms.FirstOrDefaultAsync(item => item.Id == id);
        if (room is null)
        {
            return NotFound();
        }
        if (await _context.StudioBookings.AnyAsync(booking => booking.StudioRoomId == id))
        {
            TempData["Error"] = "This studio room has booking history and cannot be deleted.";
            return RedirectToAction(nameof(ManageStudioRooms));
        }

        _context.StudioRooms.Remove(room);
        await AddAuditLogAsync("Studio", "DELETE", $"Deleted studio room '{room.Name}' (ID {id}).");
        await _context.SaveChangesAsync();

        TempData["Success"] = "Studio room deleted.";
        return RedirectToAction(nameof(ManageStudioRooms));
    }

    [HttpGet]
    public async Task<IActionResult> Reports()
    {
        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1);
        var sales = _context.SalesTransactions.AsNoTracking();
        var model = new AdminReportsViewModel
        {
            TotalSales = await sales.SumAsync(sale => (decimal?)sale.TotalAmount) ?? 0m,
            SalesThisMonth = await sales
                .Where(sale => sale.TransactionDate >= monthStart)
                .SumAsync(sale => (decimal?)sale.TotalAmount) ?? 0m,
            CompletedSalesCount = await sales.CountAsync(),
            ReservationCount = await _context.InstrumentReservations.CountAsync(),
            StudioBookingCount = await _context.StudioBookings.CountAsync(),
            RecentSales = await sales
                .OrderByDescending(sale => sale.TransactionDate)
                .Take(20)
                .ToListAsync()
        };
        return View("~/Views/Admin/Reports.cshtml", model);
    }

    private void ValidateImages(InstrumentInputModel model)
    {
        ValidateImage(model.MainImage, nameof(model.MainImage));
        if (model.AngleImages is null)
        {
            return;
        }

        foreach (var image in model.AngleImages)
        {
            ValidateImage(image, nameof(model.AngleImages));
        }
    }

    private async Task ValidateUniqueMainImageAsync(IFormFile? image, int? currentInstrumentId = null)
    {
        if (image is null || image.Length == 0)
        {
            return;
        }

        using var hash = SHA256.Create();
        await using var uploadStream = image.OpenReadStream();
        var uploadHash = Convert.ToHexString(await hash.ComputeHashAsync(uploadStream));
        var existingPaths = await _context.Instruments
            .AsNoTracking()
            .Where(item => !currentInstrumentId.HasValue || item.Id != currentInstrumentId.Value)
            .Select(item => item.ImageUrl)
            .ToListAsync();

        foreach (var path in existingPaths)
        {
            var filePath = Path.Combine(
                _environment.WebRootPath,
                path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (!System.IO.File.Exists(filePath))
            {
                continue;
            }

            await using var existingStream = System.IO.File.OpenRead(filePath);
            var existingHash = Convert.ToHexString(await hash.ComputeHashAsync(existingStream));
            if (string.Equals(uploadHash, existingHash, StringComparison.Ordinal))
            {
                ModelState.AddModelError(
                    nameof(InstrumentInputModel.MainImage),
                    "This image is already used by another instrument.");
                return;
            }
        }
    }

    private void ValidateInstrumentListing(InstrumentInputModel model)
    {
        if (!InstrumentListingModes.IsValid(model.ListingMode))
        {
            ModelState.AddModelError(nameof(model.ListingMode), "Choose a valid sale or rental listing mode.");
        }

        if (model.ListingMode != InstrumentListingModes.SaleOnly
            && (!model.DailyRentalRate.HasValue || model.DailyRentalRate.Value <= 0))
        {
            ModelState.AddModelError(nameof(model.DailyRentalRate), "Enter a daily rental rate for rental listings.");
        }

        if (model.ListingMode == InstrumentListingModes.RentOnly && model.DiscountPercent > 0)
        {
            ModelState.AddModelError(nameof(model.DiscountPercent), "Sale discounts cannot be applied to rental-only listings.");
        }

        if (model.DiscountPercent > 0
            && (!model.OriginalPrice.HasValue || model.OriginalPrice.Value <= model.Price))
        {
            ModelState.AddModelError(nameof(model.OriginalPrice), "Original price must be greater than the current price when a discount is set.");
        }
    }

    private void NormalizeInstrumentCategory(InstrumentInputModel model)
    {
        if (InstrumentCategories.TryNormalize(model.Category, out var category))
        {
            model.Category = category;
            ModelState.Remove(nameof(model.Category));
            return;
        }

        ModelState.AddModelError(nameof(model.Category), "Choose one of the seven official TuneCart categories.");
    }

    private void ValidateImage(IFormFile? image, string fieldName)
    {
        if (image is null || image.Length == 0)
        {
            return;
        }

        var extension = Path.GetExtension(image.FileName);
        if (!AllowedImageExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(fieldName, "Only JPG, PNG, and WebP images are allowed.");
        }
        if (image.Length > MaxImageSize)
        {
            ModelState.AddModelError(fieldName, "Each image must be 5 MB or smaller.");
        }
    }

    private async Task ValidateStudioRoomImageAsync(StudioRoomInputModel model, string? currentImagePath)
    {
        if (!StudioImageCatalog.PrimaryImagePaths.Contains(model.ImagePath, StringComparer.Ordinal)
            && !string.Equals(model.ImagePath, currentImagePath, StringComparison.Ordinal))
        {
            ModelState.AddModelError(nameof(model.ImagePath), "Choose one of the supplied studio images.");
        }

        if (model.ImageFile is not { Length: > 0 } image)
        {
            return;
        }

        var extension = Path.GetExtension(image.FileName);
        if (!AllowedImageExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(model.ImageFile), "Only JPG, PNG, and WebP studio images are allowed.");
        }
        if (image.Length > MaxImageSize)
        {
            ModelState.AddModelError(nameof(model.ImageFile), "The studio image must be 5 MB or smaller.");
        }

        if (image.Length <= MaxImageSize
            && AllowedImageExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase)
            && !await HasSupportedImageSignatureAsync(image))
        {
            ModelState.AddModelError(nameof(model.ImageFile), "The uploaded file is not a valid JPG, PNG, or WebP image.");
        }
    }

    private static async Task<bool> HasSupportedImageSignatureAsync(IFormFile image)
    {
        var header = new byte[12];
        await using var stream = image.OpenReadStream();
        var read = await stream.ReadAsync(header, 0, header.Length);
        var extension = Path.GetExtension(image.FileName);

        return extension.ToLowerInvariant() switch
        {
            ".png" => read >= 8 && header.Take(8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            ".jpg" or ".jpeg" => read >= 3 && header[0] == 255 && header[1] == 216 && header[2] == 255,
            ".webp" => read >= 12
                && System.Text.Encoding.ASCII.GetString(header, 0, 4) == "RIFF"
                && System.Text.Encoding.ASCII.GetString(header, 8, 4) == "WEBP",
            _ => false
        };
    }

    private async Task<string> SaveStudioImageAsync(IFormFile image)
    {
        var webRoot = _environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
        var directory = Path.Combine(webRoot, "images", "studio-uploads");
        Directory.CreateDirectory(directory);

        var extension = Path.GetExtension(image.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var filePath = Path.Combine(directory, fileName);
        await using (var stream = new FileStream(filePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await image.CopyToAsync(stream);
        }

        return $"/images/studio-uploads/{fileName}";
    }

    private void DeleteStoredStudioImage(string? imagePath)
    {
        const string uploadPrefix = "/images/studio-uploads/";
        if (string.IsNullOrWhiteSpace(imagePath)
            || !imagePath.StartsWith(uploadPrefix, StringComparison.Ordinal))
        {
            return;
        }

        var fileName = Path.GetFileName(imagePath);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return;
        }

        var webRoot = _environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
        var filePath = Path.Combine(webRoot, "images", "studio-uploads", fileName);
        if (System.IO.File.Exists(filePath))
        {
            System.IO.File.Delete(filePath);
        }
    }

    private async Task<string> SaveImageAsync(IFormFile image, ICollection<string> savedImages)
    {
        var webRoot = _environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
        var directory = Path.Combine(webRoot, "uploads", "instruments");
        Directory.CreateDirectory(directory);

        var extension = Path.GetExtension(image.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var filePath = Path.Combine(directory, fileName);
        await using (var stream = new FileStream(filePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await image.CopyToAsync(stream);
        }

        var imagePath = $"/uploads/instruments/{fileName}";
        savedImages.Add(imagePath);
        return imagePath;
    }

    private async Task<List<string>> SaveAngleImagesAsync(
        IEnumerable<IFormFile>? images,
        ICollection<string> savedImages)
    {
        var paths = new List<string>();
        if (images is null)
        {
            return paths;
        }

        foreach (var image in images.Where(item => item.Length > 0))
        {
            paths.Add(await SaveImageAsync(image, savedImages));
        }
        return paths;
    }

    private async Task SaveChangesAndCleanupAsync(IReadOnlyCollection<string> savedImages)
    {
        var saved = false;
        try
        {
            await _context.SaveChangesAsync();
            saved = true;
        }
        finally
        {
            if (!saved)
            {
                foreach (var image in savedImages)
                {
                    DeleteStoredImage(image);
                }
            }
        }
    }

    private void DeleteStoredImage(string? imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath) || !imagePath.StartsWith("/uploads/instruments/", StringComparison.Ordinal))
        {
            return;
        }

        var fileName = Path.GetFileName(imagePath);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return;
        }
        var webRoot = _environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
        var filePath = Path.Combine(webRoot, "uploads", "instruments", fileName);
        if (System.IO.File.Exists(filePath))
        {
            System.IO.File.Delete(filePath);
        }
    }

    private async Task AddAuditLogAsync(string module, string action, string description)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            throw new InvalidOperationException("The signed-in manager could not be loaded for audit logging.");
        }

        _context.AuditLogs.Add(new AuditLog
        {
            UserId = user.Id,
            UserEmail = user.Email ?? user.UserName ?? "Unknown",
            UserRole = "Manager",
            Module = module,
            Action = action,
            Description = description
        });
    }

    private static InstrumentInputModel ToInputModel(Instrument instrument) => new()
    {
        Id = instrument.Id,
        Name = instrument.Name,
        Brand = instrument.Brand,
        Category = InstrumentCategories.NormalizeForEdit(instrument.Category),
        Description = instrument.Description,
        Price = instrument.Price,
        OriginalPrice = instrument.OriginalPrice,
        DiscountPercent = instrument.DiscountPercent,
        ListingMode = instrument.ListingMode,
        DailyRentalRate = instrument.DailyRentalRate,
        WarrantyInfo = instrument.WarrantyInfo,
        StockQuantity = instrument.StockQuantity,
        ImagePath = instrument.ImageUrl
    };

    private async Task SetCurrentInstrumentImagesAsync(Instrument instrument)
    {
        ViewBag.CurrentImageUrl = instrument.ImageUrl;
        ViewBag.CurrentAngleImages = DeserializeImages(instrument.SecondaryImagesJson);
        await SetInstrumentImagePathsAsync(instrument.ImageUrl);
    }

    private async Task ValidateInstrumentImagePathAsync(string? imagePath, string? currentImagePath = null)
    {
        var imagePaths = await GetInstrumentImagePathsAsync(currentImagePath);
        ViewBag.InstrumentImagePaths = imagePaths;
        if (string.IsNullOrWhiteSpace(imagePath) || !imagePaths.Contains(imagePath, StringComparer.Ordinal))
        {
            ModelState.AddModelError(
                nameof(InstrumentInputModel.ImagePath),
                "Choose one of the available instrument images.");
        }
    }

    private async Task SetInstrumentImagePathsAsync(string? currentImagePath = null) =>
        ViewBag.InstrumentImagePaths = await GetInstrumentImagePathsAsync(currentImagePath);

    private async Task<string[]> GetInstrumentImagePathsAsync(string? currentImagePath = null)
    {
        var imagePaths = await _context.Instruments
            .AsNoTracking()
            .Select(instrument => instrument.ImageUrl)
            .Distinct()
            .ToListAsync();

        IEnumerable<string> allowedPaths = imagePaths
            .Where(IsLocalInstrumentImagePath)
            .Append("/images/placeholder-instrument.svg")
            .Distinct(StringComparer.Ordinal);
        if (IsLocalInstrumentImagePath(currentImagePath))
        {
            allowedPaths = allowedPaths.Append(currentImagePath!);
        }

        return allowedPaths
            .Distinct(StringComparer.Ordinal)
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();
    }

    private static bool IsLocalInstrumentImagePath(string? imagePath) =>
        imagePath is not null
        && imagePath.StartsWith("/images/", StringComparison.Ordinal)
        && !imagePath.Contains("..", StringComparison.Ordinal)
        && !imagePath.Contains('\\');

    private static List<string> DeserializeImages(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<string>>(json) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
