using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuneCartASP.Data;
using TuneCartASP.Models;

namespace TuneCartASP.Controllers;

public class InstrumentsController : Controller
{
    private readonly ApplicationDbContext _context;

    public InstrumentsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? brand, string? mode, string? q, string? category)
    {
        ViewBag.SelectedBrand = brand;
        ViewBag.CatalogMode = mode == "reserve" ? "reserve" : "buy";
        ViewBag.SearchTerm = q;
        ViewBag.SelectedCategory = category;
        var hasNormalizedCategory = InstrumentCategories.TryNormalize(category, out var normalizedCategory);
        ViewBag.NormalizedCategory = hasNormalizedCategory ? normalizedCategory : null;

        ViewBag.TotalInstrumentCount = await _context.Instruments.CountAsync();
        var instrumentQuery = _context.Instruments.AsNoTracking();
        if (mode == "reserve")
        {
            instrumentQuery = instrumentQuery.Where(item => item.ListingMode != InstrumentListingModes.SaleOnly);
        }
        else
        {
            instrumentQuery = instrumentQuery.Where(item => item.ListingMode == InstrumentListingModes.SaleOnly);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            instrumentQuery = instrumentQuery.Where(item =>
                item.Name.Contains(q) ||
                item.Brand.Contains(q) ||
                (item.Description != null && item.Description.Contains(q)));
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            instrumentQuery = hasNormalizedCategory
                ? instrumentQuery.Where(item => item.Category == normalizedCategory)
                : instrumentQuery.Where(item => false);
        }

        if (!string.IsNullOrWhiteSpace(brand))
        {
            instrumentQuery = instrumentQuery.Where(item => item.Brand.Contains(brand));
        }

        var instruments = await instrumentQuery
            .OrderBy(item => item.Name)
            .ToListAsync();

        ViewBag.SoldCounts = await GetSoldCountsAsync(instruments.Select(item => item.Id));
        ViewBag.RatingSummaries = await GetRatingSummariesAsync(instruments.Select(item => item.Id));
        return View(instruments);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, string? mode)
    {
        var instrument = await _context.Instruments
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id);

        if (instrument is null)
        {
            return NotFound();
        }

        var reviewsQuery = _context.InstrumentReviews
            .AsNoTracking()
            .Where(review => review.InstrumentId == id);
        var reviewCount = await reviewsQuery.CountAsync();
        var averageRating = await reviewsQuery.AverageAsync(review => (double?)review.Rating) ?? 0.0;
        var reviews = await reviewsQuery
            .OrderByDescending(review => review.CreatedAt)
            .ToListAsync();
        var soldCount = await _context.SalesItems
            .Where(item => item.InstrumentId == id)
            .SumAsync(item => (int?)item.Quantity) ?? 0;
        var relatedInstruments = await _context.Instruments
            .AsNoTracking()
            .Where(item => item.Category == instrument.Category && item.Id != id)
            .OrderBy(item => item.Name)
            .Take(6)
            .ToListAsync();
        var relatedSoldCounts = await GetSoldCountsAsync(relatedInstruments.Select(item => item.Id));
        var relatedRatings = await GetRatingSummariesAsync(relatedInstruments.Select(item => item.Id));
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isSaved = !string.IsNullOrWhiteSpace(customerId)
            && await _context.SavedInstruments.AnyAsync(item =>
                item.UserId == customerId && item.InstrumentId == id);

        ViewData["Mode"] = instrument.ListingMode == InstrumentListingModes.RentOnly
            ? "reserve"
            : instrument.ListingMode == InstrumentListingModes.SaleOnly || mode != "reserve" ? "buy" : "reserve";
        ViewBag.AngleImages = DeserializeAngleImages(instrument.SecondaryImagesJson);
        return View(new InstrumentDetailsViewModel
        {
            Instrument = instrument,
            IsSaved = isSaved,
            SoldCount = soldCount,
            AverageRating = averageRating,
            ReviewCount = reviewCount,
            Reviews = reviews,
            RelatedInstruments = relatedInstruments
                .Select(item => new RelatedInstrumentViewModel
                {
                    Instrument = item,
                    SoldCount = relatedSoldCounts.GetValueOrDefault(item.Id),
                    ReviewCount = relatedRatings.GetValueOrDefault(item.Id)?.ReviewCount ?? 0,
                    AverageRating = relatedRatings.GetValueOrDefault(item.Id)?.AverageRating ?? 0.0
                })
                .ToList(),
            Specifications = DeserializeSpecifications(instrument.SpecificationsJson)
        });
    }

    [HttpPost]
    [Authorize(Roles = "Customer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleSaved(int instrumentId)
    {
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(customerId))
        {
            return Challenge();
        }

        if (!await _context.Instruments.AnyAsync(item => item.Id == instrumentId))
        {
            return NotFound();
        }

        var savedInstrument = await _context.SavedInstruments
            .FirstOrDefaultAsync(item => item.UserId == customerId && item.InstrumentId == instrumentId);
        if (savedInstrument is null)
        {
            _context.SavedInstruments.Add(new SavedInstrument
            {
                UserId = customerId,
                InstrumentId = instrumentId,
                CreatedAt = DateTime.UtcNow
            });
        }
        else
        {
            _context.SavedInstruments.Remove(savedInstrument);
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id = instrumentId });
    }

    [HttpPost]
    [Authorize(Roles = "Customer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitReview(InstrumentReviewInputModel input)
    {
        var instrument = await _context.Instruments
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == input.InstrumentId);
        if (instrument is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Enter a rating from 1 to 5 and a review between 3 and 2,000 characters.";
            return RedirectToAction(nameof(Details), new { id = input.InstrumentId });
        }

        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(customerId))
        {
            return Challenge();
        }

        var fullName = await _context.Users
            .Where(user => user.Id == customerId)
            .Select(user => user.FullName)
            .FirstOrDefaultAsync();
        var comment = input.Comment.Trim();
        if (comment.Length < 3)
        {
            TempData["Error"] = "Your review must contain at least 3 non-space characters.";
            return RedirectToAction(nameof(Details), new { id = input.InstrumentId });
        }

        var isVerifiedPurchase = await _context.SalesItems
            .AnyAsync(item => item.InstrumentId == instrument.Id
                && item.SalesTransaction != null
                && item.SalesTransaction.CustomerId == customerId);

        _context.InstrumentReviews.Add(new InstrumentReview
        {
            InstrumentId = instrument.Id,
            CustomerId = customerId,
            CustomerName = string.IsNullOrWhiteSpace(fullName)
                ? User.Identity?.Name ?? "TuneCart Customer"
                : fullName,
            Rating = input.Rating,
            ProductQuality = input.ProductQuality,
            ValueForMoney = input.ValueForMoney,
            Comment = comment,
            IsVerifiedPurchase = isVerifiedPurchase,
            CreatedAt = DateTime.UtcNow
        });
        await _context.SaveChangesAsync();

        TempData["Success"] = "Thank you for sharing your review.";
        return RedirectToAction(nameof(Details), new { id = input.InstrumentId });
    }

    private static List<string> DeserializeAngleImages(string? imagesJson)
    {
        if (string.IsNullOrWhiteSpace(imagesJson))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<string>>(imagesJson) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private async Task<Dictionary<int, int>> GetSoldCountsAsync(IEnumerable<int> instrumentIds)
    {
        var ids = instrumentIds.Distinct().ToArray();
        if (ids.Length == 0)
        {
            return new Dictionary<int, int>();
        }

        return await _context.SalesItems
            .AsNoTracking()
            .Where(item => ids.Contains(item.InstrumentId))
            .GroupBy(item => item.InstrumentId)
            .Select(group => new { InstrumentId = group.Key, SoldCount = group.Sum(item => item.Quantity) })
            .ToDictionaryAsync(item => item.InstrumentId, item => item.SoldCount);
    }

    private async Task<Dictionary<int, InstrumentRatingSummary>> GetRatingSummariesAsync(IEnumerable<int> instrumentIds)
    {
        var ids = instrumentIds.Distinct().ToArray();
        if (ids.Length == 0)
        {
            return new Dictionary<int, InstrumentRatingSummary>();
        }

        return await _context.InstrumentReviews
            .AsNoTracking()
            .Where(review => ids.Contains(review.InstrumentId))
            .GroupBy(review => review.InstrumentId)
            .Select(group => new
            {
                InstrumentId = group.Key,
                ReviewCount = group.Count(),
                AverageRating = group.Average(review => (double)review.Rating)
            })
            .ToDictionaryAsync(
                item => item.InstrumentId,
                item => new InstrumentRatingSummary
                {
                    ReviewCount = item.ReviewCount,
                    AverageRating = item.AverageRating
                });
    }

    private static IReadOnlyDictionary<string, string> DeserializeSpecifications(string? specificationsJson)
    {
        if (string.IsNullOrWhiteSpace(specificationsJson))
        {
            return new Dictionary<string, string>();
        }

        try
        {
            var specifications = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(specificationsJson);
            return specifications?.ToDictionary(
                item => item.Key,
                item => item.Value.ToString()) ?? new Dictionary<string, string>();
        }
        catch (JsonException)
        {
            return new Dictionary<string, string>();
        }
    }
}
