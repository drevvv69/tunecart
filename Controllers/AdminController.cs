using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using TuneCartASP.Data;
using TuneCartASP.Models;

namespace TuneCartASP.Controllers
{
    [Authorize(Roles = "SystemAdmin")]
    public class AdminController : Controller
    {
        private static readonly string[] AssignableRoles = ["Manager", "Staff", "Customer"];
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ApplicationDbContext _context;

        public AdminController(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
        }

        // GET: /Admin/Dashboard
        public async Task<IActionResult> Dashboard(string? period = "All time", string? status = "All statuses")
        {
            period ??= "All time";
            status ??= "All statuses";
            var supportedPeriods = new[] { "All time", "Last 24 hours", "Last 7 days", "Last 30 days", "Last 1 year" };
            var supportedStatuses = new[] { "All statuses", "Active", "Inactive", "Pending" };
            if (!supportedPeriods.Contains(period, StringComparer.Ordinal)
                || !supportedStatuses.Contains(status, StringComparer.Ordinal))
            {
                return BadRequest("Invalid dashboard filter.");
            }

            var now = DateTime.UtcNow;
            var since = GetPeriodStart(period, now);
            var comparisonStart = since ?? now.AddDays(-365);
            var comparisonEnd = now;
            var comparisonDuration = comparisonEnd - comparisonStart;
            var previousStart = comparisonStart - comparisonDuration;
            var previousEnd = comparisonStart;
            IQueryable<ApplicationUser> accounts = _userManager.Users.AsNoTracking();
            if (status is "All statuses" or "Active")
            {
                accounts = accounts.Where(user => !user.LockoutEnd.HasValue || user.LockoutEnd <= DateTimeOffset.UtcNow);
            }
            else if (status == "Inactive")
            {
                accounts = accounts.Where(user => user.LockoutEnd.HasValue && user.LockoutEnd > DateTimeOffset.UtcNow);
            }
            IQueryable<SalesTransaction> sales = _context.SalesTransactions.AsNoTracking();
            IQueryable<StudioBooking> bookings = _context.StudioBookings.AsNoTracking();
            IQueryable<InstrumentReservation> reservations = _context.InstrumentReservations.AsNoTracking();
            if (since.HasValue)
            {
                sales = sales.Where(item => item.TransactionDate >= since.Value);
                bookings = bookings.Where(item => item.BookingDate >= since.Value);
                reservations = reservations.Where(item => item.ReservationDate >= since.Value);
            }
            if (status == "Active")
            {
                bookings = bookings.Where(item => item.Status == "Pending" || item.Status == "Confirmed");
                reservations = reservations.Where(item => item.Status == "Pending" || item.Status == "Approved");
                sales = sales.Where(item => item.Status == "Completed" || item.Status == "Processing");
            }
            else if (status == "Inactive")
            {
                bookings = bookings.Where(item => item.Status == "Cancelled" || item.Status == "Completed");
                reservations = reservations.Where(item => item.Status == "Cancelled" || item.Status == "Completed");
                sales = sales.Where(item => item.Status == "Cancelled" || item.Status == "Completed");
            }
            else if (status == "Pending")
            {
                bookings = bookings.Where(item => item.Status == "Pending");
                reservations = reservations.Where(item => item.Status == "Pending");
                sales = sales.Where(item => item.Status == "Pending");
            }

            var currentUsersAdded = await accounts.CountAsync(user =>
                user.CreatedAt >= comparisonStart && user.CreatedAt < comparisonEnd);
            var previousUsersAdded = await accounts.CountAsync(user =>
                user.CreatedAt >= previousStart && user.CreatedAt < previousEnd);
            var currentInstrumentsAdded = await _context.AuditLogs.AsNoTracking().CountAsync(log =>
                log.Module == "Inventory" && log.Action == "CREATE"
                && log.Timestamp >= comparisonStart && log.Timestamp < comparisonEnd);
            var previousInstrumentsAdded = await _context.AuditLogs.AsNoTracking().CountAsync(log =>
                log.Module == "Inventory" && log.Action == "CREATE"
                && log.Timestamp >= previousStart && log.Timestamp < previousEnd);
            var currentBookingCount = await CountBookingAndReservationEventsAsync(comparisonStart, comparisonEnd, status);
            var previousBookingCount = await CountBookingAndReservationEventsAsync(previousStart, previousEnd, status);
            var currentSales = _context.SalesTransactions.AsNoTracking()
                .Where(item => item.Status == "Completed"
                    && item.TransactionDate >= comparisonStart
                    && item.TransactionDate < comparisonEnd);
            var previousSales = _context.SalesTransactions.AsNoTracking()
                .Where(item => item.Status == "Completed"
                    && item.TransactionDate >= previousStart
                    && item.TransactionDate < previousEnd);
            var currentSalesCount = await currentSales.CountAsync();
            var previousSalesCount = await previousSales.CountAsync();
            var currentRevenue = await currentSales.SumAsync(item => (decimal?)item.TotalAmount) ?? 0m;
            var previousRevenue = await previousSales.SumAsync(item => (decimal?)item.TotalAmount) ?? 0m;

            var drive = new DriveInfo(Path.GetPathRoot(Directory.GetCurrentDirectory())!);
            var totalBytes = drive.TotalSize;
            var freeBytes = drive.AvailableFreeSpace;
            var imageDirectory = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images");
            var mediaBytes = Directory.Exists(imageDirectory)
                ? Directory.EnumerateFiles(imageDirectory, "*", SearchOption.AllDirectories)
                    .Sum(file => new FileInfo(file).Length)
                : 0L;
            var databaseTimer = Stopwatch.StartNew();
            var databaseConnected = await _context.Database.CanConnectAsync();
            databaseTimer.Stop();

            var model = new AdminDashboardViewModel
            {
                TotalAccounts = await accounts.CountAsync(),
                AuditEventsToday = await _context.AuditLogs.CountAsync(log => log.Timestamp >= now.Date),
                TotalInstruments = await _context.Instruments.CountAsync(),
                ActiveBookingsAndRentals = await bookings.CountAsync() + await reservations.CountAsync(),
                CompletedSalesCount = await sales.CountAsync(item => item.Status == "Completed"),
                CompletedSalesRevenue = await sales
                    .Where(item => item.Status == "Completed")
                    .SumAsync(item => (decimal?)item.TotalAmount) ?? 0m,
                UserComparison = FormatPeriodComparison(currentUsersAdded, previousUsersAdded, period == "All time" ? "new in the last year" : "new"),
                InstrumentComparison = FormatPeriodComparison(currentInstrumentsAdded, previousInstrumentsAdded, period == "All time" ? "added in the last year" : "added"),
                BookingComparison = FormatPeriodComparison(currentBookingCount, previousBookingCount, period == "All time" ? "in the last year" : "in period"),
                SalesComparison = FormatSalesComparison(currentSalesCount, previousSalesCount, currentRevenue, previousRevenue),
                AuditLogs = await _context.AuditLogs.AsNoTracking()
                    .OrderByDescending(log => log.Timestamp)
                    .Take(12)
                    .ToListAsync(),
                PeriodFilter = period!,
                StatusFilter = status!,
                CheckedAt = DateTime.Now.ToString("MMM dd, yyyy h:mm:ss tt", CultureInfo.InvariantCulture),
                StorageUsedGb = Math.Max(0, totalBytes - freeBytes) / 1024d / 1024d / 1024d,
                StorageTotalGb = totalBytes / 1024d / 1024d / 1024d,
                StorageFreeGb = freeBytes / 1024d / 1024d / 1024d,
                MediaStorageMb = mediaBytes / 1024d / 1024d,
                DatabaseLatencyMs = databaseConnected ? databaseTimer.Elapsed.TotalMilliseconds : -1,
                ErrorsLast24Hours = await CountErrorsSinceAsync(now.AddHours(-24)),
                ErrorsLast7Days = await CountErrorsSinceAsync(now.AddDays(-7))
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> SystemStatus()
        {
            var now = DateTime.UtcNow;
            var drive = new DriveInfo(Path.GetPathRoot(Directory.GetCurrentDirectory())!);
            var imageDirectory = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images");
            var mediaBytes = Directory.Exists(imageDirectory)
                ? Directory.EnumerateFiles(imageDirectory, "*", SearchOption.AllDirectories)
                    .Sum(file => new FileInfo(file).Length)
                : 0L;
            var timer = Stopwatch.StartNew();
            var connected = await _context.Database.CanConnectAsync();
            timer.Stop();
            var errorsLast24Hours = connected
                ? await CountErrorsSinceAsync(now.AddHours(-24))
                : (int?)null;
            var errorsLast7Days = connected
                ? await CountErrorsSinceAsync(now.AddDays(-7))
                : (int?)null;
            return Json(new
            {
                checkedAt = DateTime.Now.ToString("MMM dd, yyyy h:mm:ss tt", CultureInfo.InvariantCulture),
                databaseConnected = connected,
                databaseLatencyMs = connected ? Math.Round(timer.Elapsed.TotalMilliseconds, 1) : (double?)null,
                driveUsedGb = Math.Max(0, drive.TotalSize - drive.AvailableFreeSpace) / 1024d / 1024d / 1024d,
                driveTotalGb = drive.TotalSize / 1024d / 1024d / 1024d,
                driveFreeGb = drive.AvailableFreeSpace / 1024d / 1024d / 1024d,
                mediaStorageMb = mediaBytes / 1024d / 1024d,
                errorsLast24Hours,
                errorsLast7Days,
                runtime = Environment.Version.ToString(),
                environment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().EnvironmentName
            });
        }

        // GET: /Admin/AuditTrail
        public async Task<IActionResult> AuditTrail(
            string? search,
            string? user,
            string? timeRange = "All time",
            DateTime? startDate = null,
            DateTime? endDate = null)
        {
            if (!ValidateAuditFilters(timeRange, startDate, endDate))
            {
                return BadRequest("The audit date range is invalid.");
            }

            search = search?.Trim();
            user = user?.Trim();
            var actorIds = await FindActorIdsAsync(user);
            var query = ApplyAuditFilters(
                _context.AuditLogs.AsNoTracking(), search, user, timeRange!, startDate, endDate, actorIds);
            var totalCount = await query.CountAsync();
            var entries = await query
                .OrderByDescending(log => log.Timestamp)
                .Take(1000)
                .ToListAsync();
            var model = new AuditTrailViewModel
            {
                Search = search,
                User = user,
                TimeRange = timeRange!,
                StartDate = startDate?.Date,
                EndDate = endDate?.Date,
                TotalCount = totalCount,
                Modules = await _context.AuditLogs.AsNoTracking()
                    .Select(log => log.Module)
                    .Distinct()
                    .OrderBy(value => value)
                    .ToListAsync(),
                Entries = entries
            };
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> ExportAuditCsv(
            string? search,
            string? user,
            string? timeRange = "All time",
            DateTime? startDate = null,
            DateTime? endDate = null)
        {
            if (!ValidateAuditFilters(timeRange, startDate, endDate))
            {
                return BadRequest("The audit date range is invalid.");
            }

            var actorIds = await FindActorIdsAsync(user?.Trim());
            var entries = await ApplyAuditFilters(
                    _context.AuditLogs.AsNoTracking(), search?.Trim(), user?.Trim(), timeRange!, startDate, endDate, actorIds)
                .OrderByDescending(log => log.Timestamp)
                .Take(10000)
                .ToListAsync();
            var csv = new StringBuilder();
            csv.AppendLine("Event,User,Role,Target,Time,IP Address");
            foreach (var entry in entries)
            {
                AppendCsvRow(csv, entry.Action, entry.UserEmail, entry.UserRole, entry.Description,
                    entry.Timestamp.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), "Not recorded");
            }

            await LogAdminEventAsync("EXPORT_AUDIT_CSV", $"Exported CSV audit trail ({entries.Count} events).");
            return File(new UTF8Encoding(true).GetBytes(csv.ToString()), "text/csv; charset=utf-8",
                $"audit-trail-{DateTime.UtcNow:yyyy-MM-dd}.csv");
        }

        [HttpGet]
        public async Task<IActionResult> ExportAuditPdf(
            string? search,
            string? user,
            string? timeRange = "All time",
            DateTime? startDate = null,
            DateTime? endDate = null)
        {
            if (!ValidateAuditFilters(timeRange, startDate, endDate))
            {
                return BadRequest("The audit date range is invalid.");
            }

            var actorIds = await FindActorIdsAsync(user?.Trim());
            var entries = await ApplyAuditFilters(
                    _context.AuditLogs.AsNoTracking(), search?.Trim(), user?.Trim(), timeRange!, startDate, endDate, actorIds)
                .OrderByDescending(log => log.Timestamp)
                .Take(10000)
                .ToListAsync();
            var periodLabel = $"{timeRange}: {startDate?.ToString("yyyy-MM-dd") ?? "—"} to {endDate?.ToString("yyyy-MM-dd") ?? "—"}";
            var pdf = BuildAuditPdf(entries, periodLabel);
            await LogAdminEventAsync("EXPORT_AUDIT_PDF", $"Exported PDF audit trail ({entries.Count} events).");
            return File(pdf, "application/pdf", $"audit-trail-{DateTime.UtcNow:yyyy-MM-dd}.pdf");
        }

        // GET: /Admin/HistoricalRecords
        public async Task<IActionResult> HistoricalRecords(
            string? recordType,
            DateTime? dateFrom,
            DateTime? dateTo,
            string? search)
        {
            var supportedTypes = new[] { "All", "Sales", "Reservations", "Studio Bookings" };
            recordType = string.IsNullOrWhiteSpace(recordType) ? "All" : recordType;
            if (!supportedTypes.Contains(recordType, StringComparer.Ordinal))
            {
                return BadRequest("Invalid historical record type.");
            }
            if (dateFrom.HasValue && dateTo.HasValue && dateTo.Value.Date < dateFrom.Value.Date)
            {
                return BadRequest("Date To must be on or after Date From.");
            }

            search = search?.Trim();
            var dateToExclusive = dateTo?.Date.AddDays(1);
            var model = new AdminHistoricalRecordsViewModel
            {
                RecordType = recordType,
                DateFrom = dateFrom?.Date,
                DateTo = dateTo?.Date,
                Search = search
            };

            if (recordType is "All" or "Sales")
            {
                var sales = _context.SalesTransactions.AsNoTracking();
                if (dateFrom.HasValue)
                    sales = sales.Where(item => item.TransactionDate >= dateFrom.Value.Date);
                if (dateToExclusive.HasValue)
                    sales = sales.Where(item => item.TransactionDate < dateToExclusive.Value);
                if (!string.IsNullOrWhiteSpace(search))
                    sales = sales.Where(item => item.InvoiceNumber.Contains(search) || item.CustomerId.Contains(search));

                model.Sales = await sales
                    .OrderByDescending(item => item.TransactionDate)
                    .Take(100)
                    .ToListAsync();
            }

            if (recordType is "All" or "Reservations")
            {
                IQueryable<InstrumentReservation> reservations = _context.InstrumentReservations
                    .AsNoTracking()
                    .Include(item => item.Instrument);
                if (dateFrom.HasValue)
                    reservations = reservations.Where(item => item.ReservationDate >= dateFrom.Value.Date);
                if (dateToExclusive.HasValue)
                    reservations = reservations.Where(item => item.ReservationDate < dateToExclusive.Value);
                if (!string.IsNullOrWhiteSpace(search))
                {
                    reservations = reservations.Where(item =>
                        item.CustomerId.Contains(search)
                        || item.Instrument!.Name.Contains(search));
                }

                model.Reservations = await reservations
                    .OrderByDescending(item => item.ReservationDate)
                    .Take(100)
                    .ToListAsync();
            }

            if (recordType is "All" or "Studio Bookings")
            {
                IQueryable<StudioBooking> bookings = _context.StudioBookings
                    .AsNoTracking()
                    .Include(item => item.StudioRoom);
                if (dateFrom.HasValue)
                    bookings = bookings.Where(item => item.BookingDate >= dateFrom.Value.Date);
                if (dateToExclusive.HasValue)
                    bookings = bookings.Where(item => item.BookingDate < dateToExclusive.Value);
                if (!string.IsNullOrWhiteSpace(search))
                {
                    bookings = bookings.Where(item =>
                        item.ReferenceCode.Contains(search)
                        || item.CustomerId.Contains(search)
                        || item.StudioRoom!.Name.Contains(search));
                }

                model.StudioBookings = await bookings
                    .OrderByDescending(item => item.BookingDate)
                    .Take(100)
                    .ToListAsync();
            }

            return View(model);
        }

        // GET: /Admin/ManageUsers
        public async Task<IActionResult> ManageUsers(string? searchQuery, string? roleFilter, string? statusFilter)
        {
            searchQuery = searchQuery?.Trim();
            roleFilter = string.IsNullOrWhiteSpace(roleFilter) ? "All" : roleFilter;
            statusFilter = string.IsNullOrWhiteSpace(statusFilter) ? "All" : statusFilter;
            if (!new[] { "All", "Customer", "Staff", "Manager", "SystemAdmin" }.Contains(roleFilter, StringComparer.Ordinal)
                || !new[] { "All", "Active", "Inactive" }.Contains(statusFilter, StringComparer.Ordinal))
            {
                return BadRequest("Invalid account filter.");
            }

            var users = await _userManager.Users.AsNoTracking().ToListAsync();
            var userList = new List<UserRoleViewModel>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                var currentRole = roles.FirstOrDefault() ?? user.RoleType ?? "Customer";
                bool isLocked = user.LockoutEnd.HasValue && user.LockoutEnd > DateTimeOffset.UtcNow;

                userList.Add(new UserRoleViewModel
                {
                    UserId = user.Id,
                    FullName = user.FullName ?? "N/A",
                    UserName = user.UserName ?? user.Email ?? "Unknown",
                    Email = user.Email ?? user.UserName ?? "Unknown",
                    Role = currentRole,
                    IsLockedOut = isLocked,
                    PhoneNumber = user.PhoneNumber,
                    EmailConfirmed = user.EmailConfirmed,
                    CreatedAt = user.CreatedAt
                });
            }

            if (!string.IsNullOrWhiteSpace(searchQuery))
                userList = userList.Where(u =>
                    u.FullName.Contains(searchQuery, StringComparison.OrdinalIgnoreCase) ||
                    u.UserName.Contains(searchQuery, StringComparison.OrdinalIgnoreCase) ||
                    u.Email.Contains(searchQuery, StringComparison.OrdinalIgnoreCase) ||
                    (u.PhoneNumber?.Contains(searchQuery, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();

            if (roleFilter != "All")
                userList = userList.Where(u => u.Role == roleFilter).ToList();

            if (statusFilter != "All")
                userList = userList.Where(u => statusFilter == "Inactive" ? u.IsLockedOut : !u.IsLockedOut).ToList();

            ViewBag.SearchQuery = searchQuery;
            ViewBag.RoleFilter = roleFilter;
            ViewBag.StatusFilter = statusFilter;
            ViewBag.AssignableRoles = AssignableRoles;

            return View(userList.OrderBy(user => user.FullName, StringComparer.OrdinalIgnoreCase).ToList());
        }

        [HttpGet]
        public IActionResult Provision() => RedirectToAction(nameof(ManageUsers), new { openAdd = true });

        [HttpGet("/Admin/CreateStaffAccount")]
        public IActionResult CreateStaffAccountLegacy() =>
            RedirectToAction(nameof(ManageUsers), new { openAdd = true });

        [HttpGet]
        public async Task<IActionResult> ExportUsersCsv(string? searchQuery, string? roleFilter, string? statusFilter)
        {
            var filtered = await GetFilteredUsersAsync(searchQuery, roleFilter, statusFilter);
            if (filtered is null)
            {
                return BadRequest("Invalid account filter.");
            }

            var csv = new StringBuilder();
            csv.AppendLine("Name,Username,Email,Role,Status,Phone,CreatedAt");
            foreach (var user in filtered)
            {
                AppendCsvRow(csv, user.FullName, user.UserName, user.Email,
                    user.Role == "SystemAdmin" ? "Admin" : user.Role,
                    user.IsLockedOut ? "Inactive" : "Active",
                    user.PhoneNumber ?? string.Empty,
                    user.CreatedAt?.ToString("O", CultureInfo.InvariantCulture) ?? string.Empty);
            }

            await LogAdminEventAsync("EXPORT_USERS_CSV", $"Exported CSV accounts ({filtered.Count} accounts).");
            return File(new UTF8Encoding(true).GetBytes(csv.ToString()), "text/csv; charset=utf-8",
                $"tunecart-accounts-{DateTime.UtcNow:yyyy-MM-dd}.csv");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetUserPassword(string userId, string newPassword)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user is null || string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 8)
            {
                TempData["ErrorMessage"] = "Choose an account and enter a password with at least 8 characters.";
                return RedirectToAction(nameof(ManageUsers));
            }

            if (await _userManager.IsInRoleAsync(user, "SystemAdmin"))
            {
                TempData["ErrorMessage"] = "SystemAdmin account passwords cannot be reset from this screen.";
                return RedirectToAction(nameof(ManageUsers));
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, newPassword);
            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] = string.Join(" ", result.Errors.Select(error => error.Description));
                return RedirectToAction(nameof(ManageUsers));
            }

            await LogAdminEventAsync("RESET_PASSWORD", $"Reset password for account {user.Email}.");
            TempData["StatusMessage"] = $"Password reset for {user.Email}.";
            return RedirectToAction(nameof(ManageUsers));
        }

        // POST: /Admin/UpdateRole (SystemAdmin role is strictly fixed and immutable)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateRole(string userId, string newRole)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null
                || !AssignableRoles.Contains(newRole, StringComparer.Ordinal)
                || !await _roleManager.RoleExistsAsync(newRole))
            {
                TempData["ErrorMessage"] = "Choose a valid role.";
                return RedirectToAction(nameof(ManageUsers));
            }

            var currentRoles = await _userManager.GetRolesAsync(user);

            // Prevent modifying SystemAdmin accounts or promoting via dropdown
            if (currentRoles.Contains("SystemAdmin") || newRole == "SystemAdmin")
            {
                TempData["ErrorMessage"] = "SystemAdmin roles are fixed and cannot be modified.";
                return RedirectToAction(nameof(ManageUsers));
            }

            var oldRole = currentRoles.FirstOrDefault() ?? "None";
            var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
            if (!removeResult.Succeeded)
            {
                TempData["ErrorMessage"] = string.Join(" ", removeResult.Errors.Select(error => error.Description));
                return RedirectToAction(nameof(ManageUsers));
            }

            var addResult = await _userManager.AddToRoleAsync(user, newRole);
            if (!addResult.Succeeded)
            {
                TempData["ErrorMessage"] = string.Join(" ", addResult.Errors.Select(error => error.Description));
                return RedirectToAction(nameof(ManageUsers));
            }

            user.RoleType = newRole;
            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                TempData["ErrorMessage"] = string.Join(" ", updateResult.Errors.Select(error => error.Description));
                return RedirectToAction(nameof(ManageUsers));
            }

            var adminUser = await _userManager.GetUserAsync(User);
            _context.AuditLogs.Add(new AuditLog
            {
                UserId = adminUser?.Id ?? "SYSTEM",
                UserEmail = adminUser?.Email ?? "SystemAdmin",
                UserRole = "SystemAdmin",
                Module = "Accounts",
                Action = "ROLE_CHANGE",
                Description = $"Changed role for {user.Email} from '{oldRole}' to '{newRole}'."
            });
            await _context.SaveChangesAsync();

            TempData["StatusMessage"] = $"Updated {user.Email} to {newRole}.";
            return RedirectToAction(nameof(ManageUsers));
        }

        // POST: /Admin/ToggleStatus (Fixes MySQL datetime overflow & protects SystemAdmin)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return RedirectToAction(nameof(ManageUsers));

            if (await _userManager.IsInRoleAsync(user, "SystemAdmin"))
            {
                TempData["ErrorMessage"] = "SystemAdmin accounts cannot be suspended.";
                return RedirectToAction(nameof(ManageUsers));
            }

            bool isCurrentlyLocked = user.LockoutEnd.HasValue && user.LockoutEnd > DateTimeOffset.UtcNow;

            // Use AddYears(100) instead of MaxValue so MySQL DATETIME column never overflows
            user.LockoutEnd = isCurrentlyLocked ? null : DateTimeOffset.UtcNow.AddYears(100);
            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                TempData["ErrorMessage"] = string.Join(" ", updateResult.Errors.Select(error => error.Description));
                return RedirectToAction(nameof(ManageUsers));
            }

            var adminUser = await _userManager.GetUserAsync(User);
            _context.AuditLogs.Add(new AuditLog
            {
                UserId = adminUser?.Id ?? "SYSTEM",
                UserEmail = adminUser?.Email ?? "SystemAdmin",
                UserRole = "SystemAdmin",
                Module = "Accounts",
                Action = isCurrentlyLocked ? "ACTIVATE_USER" : "SUSPEND_USER",
                Description = $"{(isCurrentlyLocked ? "Activated" : "Suspended")} account {user.Email}."
            });
            await _context.SaveChangesAsync();

            TempData["StatusMessage"] = $"{(isCurrentlyLocked ? "Activated" : "Suspended")} {user.Email}.";
            return RedirectToAction(nameof(ManageUsers));
        }

        // POST: /Admin/CreateStaffAccount
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateStaffAccount(string fullName, string email, string role, string tempPassword)
        {
            if (string.IsNullOrWhiteSpace(fullName)
                || string.IsNullOrWhiteSpace(email)
                || string.IsNullOrWhiteSpace(tempPassword)
                || !new[] { "Staff", "Manager" }.Contains(role, StringComparer.Ordinal)
                || !await _roleManager.RoleExistsAsync(role))
            {
                TempData["ErrorMessage"] = "Enter a name, email, temporary password, and a valid Staff or Manager role.";
                return RedirectToAction(nameof(ManageUsers));
            }

            fullName = fullName.Trim();
            email = email.Trim();
            if (await _userManager.FindByEmailAsync(email) != null)
            {
                TempData["ErrorMessage"] = $"An account with {email} already exists.";
                return RedirectToAction(nameof(ManageUsers));
            }

            var newUser = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                RoleType = role,
                EmailConfirmed = true,
                MustChangePassword = true
            };

            var result = await _userManager.CreateAsync(newUser, tempPassword);
            if (result.Succeeded)
            {
                var addRoleResult = await _userManager.AddToRoleAsync(newUser, role);
                if (!addRoleResult.Succeeded)
                {
                    var deleteResult = await _userManager.DeleteAsync(newUser);
                    var cleanupErrors = deleteResult.Succeeded
                        ? Array.Empty<string>()
                        : deleteResult.Errors.Select(error => $"Cleanup: {error.Description}");
                    TempData["ErrorMessage"] = string.Join(
                        " ",
                        addRoleResult.Errors.Select(error => error.Description).Concat(cleanupErrors));
                    return RedirectToAction(nameof(ManageUsers));
                }
                var adminUser = await _userManager.GetUserAsync(User);
                _context.AuditLogs.Add(new AuditLog
                {
                    UserId = adminUser?.Id ?? "SYSTEM",
                    UserEmail = adminUser?.Email ?? "SystemAdmin",
                    UserRole = "SystemAdmin",
                    Module = "Accounts",
                    Action = "PROVISION_USER",
                    Description = $"Provisioned {role} account for {fullName} ({email})."
                });
                await _context.SaveChangesAsync();
                TempData["StatusMessage"] = $"Provisioned {role} account for {email}.";
            }
            else
            {
                TempData["ErrorMessage"] = string.Join(" ", result.Errors.Select(e => e.Description));
            }

            return RedirectToAction(nameof(ManageUsers));
        }

        private static DateTime? GetPeriodStart(string period, DateTime now) => period switch
        {
            "Last 24 hours" => now.AddHours(-24),
            "Last 7 days" => now.AddDays(-7),
            "Last 30 days" => now.AddDays(-30),
            "Last 1 year" => now.AddYears(-1),
            _ => null
        };

        private async Task<int> CountBookingAndReservationEventsAsync(
            DateTime start,
            DateTime end,
            string status)
        {
            var bookings = _context.StudioBookings.AsNoTracking()
                .Where(item => item.BookingDate >= start && item.BookingDate < end);
            var reservations = _context.InstrumentReservations.AsNoTracking()
                .Where(item => item.ReservationDate >= start && item.ReservationDate < end);

            if (status == "Active")
            {
                bookings = bookings.Where(item => item.Status == "Pending" || item.Status == "Confirmed");
                reservations = reservations.Where(item => item.Status == "Pending" || item.Status == "Approved");
            }
            else if (status == "Inactive")
            {
                bookings = bookings.Where(item => item.Status == "Cancelled" || item.Status == "Completed");
                reservations = reservations.Where(item => item.Status == "Cancelled" || item.Status == "Completed");
            }
            else if (status == "Pending")
            {
                bookings = bookings.Where(item => item.Status == "Pending");
                reservations = reservations.Where(item => item.Status == "Pending");
            }

            return await bookings.CountAsync() + await reservations.CountAsync();
        }

        private static string FormatPeriodComparison(int current, int previous, string activity)
        {
            var delta = current - previous;
            var deltaText = delta > 0 ? $"+{delta}" : delta.ToString(CultureInfo.InvariantCulture);
            return $"{current} {activity} · {deltaText} vs prior period";
        }

        private static string FormatSalesComparison(
            int currentCount,
            int previousCount,
            decimal currentRevenue,
            decimal previousRevenue)
        {
            var countDelta = currentCount - previousCount;
            var revenueDelta = currentRevenue - previousRevenue;
            var countText = countDelta > 0 ? $"+{countDelta}" : countDelta.ToString(CultureInfo.InvariantCulture);
            var revenueText = revenueDelta >= 0 ? $"+₱{revenueDelta:N2}" : $"-₱{Math.Abs(revenueDelta):N2}";
            return $"{countText} sales · {revenueText} vs prior period";
        }

        private async Task<int> CountErrorsSinceAsync(DateTime since) =>
            await _context.AuditLogs.AsNoTracking().CountAsync(log =>
                log.Timestamp >= since
                && (EF.Functions.Like(log.Action, "%ERROR%")
                    || EF.Functions.Like(log.Action, "%FAIL%")
                    || EF.Functions.Like(log.Description, "%error%")
                    || EF.Functions.Like(log.Description, "%failed%")));

        private static bool ValidateAuditFilters(string? timeRange, DateTime? startDate, DateTime? endDate) =>
            new[] { "All time", "Last 24 hours", "Last 7 days", "Last 30 days" }
                .Contains(timeRange, StringComparer.Ordinal)
            && (!startDate.HasValue || !endDate.HasValue || startDate.Value.Date <= endDate.Value.Date);

        private static IQueryable<AuditLog> ApplyAuditFilters(
            IQueryable<AuditLog> query,
            string? search,
            string? user,
            string timeRange,
            DateTime? startDate,
            DateTime? endDate,
            IReadOnlyList<string>? actorIds)
        {
            var now = DateTime.UtcNow;
            var since = timeRange switch
            {
                "Last 24 hours" => now.AddHours(-24),
                "Last 7 days" => now.AddDays(-7),
                "Last 30 days" => now.AddDays(-30),
                _ => (DateTime?)null
            };
            if (since.HasValue)
            {
                query = query.Where(log => log.Timestamp >= since.Value);
            }

            if (startDate.HasValue)
            {
                query = query.Where(log => log.Timestamp >= startDate.Value.Date);
            }
            if (endDate.HasValue)
            {
                var endExclusive = endDate.Value.Date.AddDays(1);
                query = query.Where(log => log.Timestamp < endExclusive);
            }
            if (!string.IsNullOrWhiteSpace(user))
            {
                var matchingIds = actorIds ?? [];
                query = query.Where(log =>
                    log.UserEmail.Contains(user)
                    || log.UserId.Contains(user)
                    || matchingIds.Contains(log.UserId));
            }
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(log =>
                    log.Action.Contains(search)
                    || log.Module.Contains(search)
                    || log.Description.Contains(search)
                    || log.UserEmail.Contains(search));
            }

            return query;
        }

        private Task<List<string>> FindActorIdsAsync(string? userSearch)
        {
            if (string.IsNullOrWhiteSpace(userSearch))
            {
                return Task.FromResult(new List<string>());
            }

            return _userManager.Users
                .Where(account => account.FullName.Contains(userSearch) || (account.Email ?? string.Empty).Contains(userSearch))
                .Select(account => account.Id)
                .ToListAsync();
        }

        private async Task<List<UserRoleViewModel>?> GetFilteredUsersAsync(
            string? searchQuery,
            string? roleFilter,
            string? statusFilter)
        {
            roleFilter = string.IsNullOrWhiteSpace(roleFilter) ? "All" : roleFilter;
            statusFilter = string.IsNullOrWhiteSpace(statusFilter) ? "All" : statusFilter;
            if (!new[] { "All", "Customer", "Staff", "Manager", "SystemAdmin" }.Contains(roleFilter, StringComparer.Ordinal)
                || !new[] { "All", "Active", "Inactive" }.Contains(statusFilter, StringComparer.Ordinal))
            {
                return null;
            }

            searchQuery = searchQuery?.Trim();
            var filtered = new List<UserRoleViewModel>();
            foreach (var user in await _userManager.Users.AsNoTracking().ToListAsync())
            {
                var roles = await _userManager.GetRolesAsync(user);
                var role = roles.FirstOrDefault() ?? user.RoleType ?? "Customer";
                var isLocked = user.LockoutEnd.HasValue && user.LockoutEnd > DateTimeOffset.UtcNow;
                var item = new UserRoleViewModel
                {
                    UserId = user.Id,
                    FullName = user.FullName ?? "N/A",
                    UserName = user.UserName ?? user.Email ?? "Unknown",
                    Email = user.Email ?? user.UserName ?? "Unknown",
                    PhoneNumber = user.PhoneNumber,
                    Role = role,
                    IsLockedOut = isLocked,
                    EmailConfirmed = user.EmailConfirmed,
                    CreatedAt = user.CreatedAt
                };
                if (roleFilter != "All" && item.Role != roleFilter)
                {
                    continue;
                }
                if (statusFilter == "Active" && item.IsLockedOut
                    || statusFilter == "Inactive" && !item.IsLockedOut)
                {
                    continue;
                }
                if (!string.IsNullOrWhiteSpace(searchQuery)
                    && !item.FullName.Contains(searchQuery, StringComparison.OrdinalIgnoreCase)
                    && !item.UserName.Contains(searchQuery, StringComparison.OrdinalIgnoreCase)
                    && !item.Email.Contains(searchQuery, StringComparison.OrdinalIgnoreCase)
                    && !(item.PhoneNumber?.Contains(searchQuery, StringComparison.OrdinalIgnoreCase) ?? false))
                {
                    continue;
                }
                filtered.Add(item);
            }

            return filtered.OrderBy(user => user.FullName, StringComparer.OrdinalIgnoreCase).ToList();
        }

        private async Task LogAdminEventAsync(string action, string description)
        {
            var admin = await _userManager.GetUserAsync(User);
            _context.AuditLogs.Add(new AuditLog
            {
                UserId = admin?.Id ?? "SYSTEM",
                UserEmail = admin?.Email ?? "SystemAdmin",
                UserRole = "SystemAdmin",
                Module = "Accounts",
                Action = action,
                Description = description
            });
            await _context.SaveChangesAsync();
        }

        private static void AppendCsvRow(StringBuilder csv, params string[] values)
        {
            csv.AppendLine(string.Join(",", values.Select(value =>
            {
                var cell = (value ?? string.Empty).Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ");
                if (cell.Length > 0 && cell[0] is '=' or '+' or '-' or '@')
                {
                    cell = "'" + cell;
                }

                return $"\"{cell}\"";
            })));
        }

        private static byte[] BuildAuditPdf(IReadOnlyList<AuditLog> entries, string periodLabel)
        {
            const int rowsPerPage = 34;
            var pageCount = Math.Max(1, (int)Math.Ceiling(entries.Count / (double)rowsPerPage));
            var objects = new List<byte[]>();

            byte[] Object(string value) => Encoding.Latin1.GetBytes(value);
            objects.Add(Object("<< /Type /Catalog /Pages 2 0 R >>"));
            objects.Add(Array.Empty<byte>());
            objects.Add(Object("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"));

            var pageObjectIds = new List<int>();
            for (var pageIndex = 0; pageIndex < pageCount; pageIndex++)
            {
                var contentObjectId = objects.Count + 1;
                var pageObjectId = contentObjectId + 1;
                pageObjectIds.Add(pageObjectId);

                var content = new StringBuilder();
                content.AppendLine("BT /F1 15 Tf 38 758 Td (TuneCart Audit Trail) Tj ET");
                content.AppendLine($"BT /F1 8 Tf 38 742 Td ({PdfEscape($"Generated {DateTime.Now:yyyy-MM-dd HH:mm:ss} | {periodLabel}")}) Tj ET");
                content.AppendLine("0.04 0.09 0.17 rg 36 713 540 18 re f");
                content.AppendLine("1 1 1 rg BT /F1 8 Tf 42 719 Td (Event | User | Target | Time | IP Address) Tj ET");

                var pageEntries = entries.Skip(pageIndex * rowsPerPage).Take(rowsPerPage).ToList();
                for (var rowIndex = 0; rowIndex < pageEntries.Count; rowIndex++)
                {
                    var entry = pageEntries[rowIndex];
                    var y = 699 - rowIndex * 19;
                    if (rowIndex % 2 == 1)
                    {
                        content.AppendLine($"0.95 0.96 0.97 rg 36 {y - 4} 540 18 re f");
                    }

                    var eventText = FitPdfText(entry.Action, 22);
                    var userText = FitPdfText(entry.UserEmail, 25);
                    var targetText = FitPdfText(entry.Description, 58);
                    var timeText = entry.Timestamp.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                    content.AppendLine($"0.08 0.10 0.13 rg BT /F1 7 Tf 42 {y} Td ({PdfEscape(eventText)} | {PdfEscape(userText)} | {PdfEscape(targetText)} | {timeText} | Not recorded) Tj ET");
                }

                content.AppendLine($"BT /F1 8 Tf 520 24 Td (Page {pageIndex + 1} of {pageCount}) Tj ET");
                var stream = Encoding.Latin1.GetBytes(content.ToString());
                objects.Add(Object($"<< /Length {stream.Length} >>\nstream\n")
                    .Concat(stream)
                    .Concat(Object("\nendstream"))
                    .ToArray());
                objects.Add(Object($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 3 0 R >> >> /Contents {contentObjectId} 0 R >>"));
            }

            var kids = string.Join(" ", pageObjectIds.Select(id => $"{id} 0 R"));
            objects[1] = Object($"<< /Type /Pages /Kids [{kids}] /Count {pageObjectIds.Count} >>");
            using var output = new MemoryStream();
            output.Write(Encoding.ASCII.GetBytes("%PDF-1.4\n"));
            var offsets = new List<long> { 0 };
            for (var index = 0; index < objects.Count; index++)
            {
                offsets.Add(output.Position);
                output.Write(Encoding.ASCII.GetBytes($"{index + 1} 0 obj\n"));
                output.Write(objects[index]);
                output.Write(Encoding.ASCII.GetBytes("\nendobj\n"));
            }

            var xrefOffset = output.Position;
            output.Write(Encoding.ASCII.GetBytes($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n"));
            foreach (var offset in offsets.Skip(1))
            {
                output.Write(Encoding.ASCII.GetBytes($"{offset:0000000000} 00000 n \n"));
            }
            output.Write(Encoding.ASCII.GetBytes(
                $"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefOffset}\n%%EOF"));
            return output.ToArray();
        }

        private static string FitPdfText(string value, int maxLength) =>
            value.Length <= maxLength ? value : value[..(maxLength - 1)] + "…";

        private static string PdfEscape(string value)
        {
            var ascii = new string(value.Select(character =>
                    character is >= ' ' and <= '~' ? character : '?')
                .ToArray());
            return ascii.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
        }
    }
}