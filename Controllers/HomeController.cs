using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuneCartASP.Data;
using TuneCartASP.Models;

namespace TuneCartASP.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var instruments = await _context.Instruments
            .AsNoTracking()
            .OrderByDescending(item => item.DiscountPercent)
            .ThenBy(item => item.Name)
            .Take(24)
            .ToListAsync();

        var instrumentIds = instruments.Select(item => item.Id).ToArray();
        ViewBag.SoldCounts = await _context.SalesItems
            .AsNoTracking()
            .Where(item => instrumentIds.Contains(item.InstrumentId))
            .GroupBy(item => item.InstrumentId)
            .Select(group => new { InstrumentId = group.Key, SoldCount = group.Sum(item => item.Quantity) })
            .ToDictionaryAsync(item => item.InstrumentId, item => item.SoldCount);
        ViewBag.RatingSummaries = await _context.InstrumentReviews
            .AsNoTracking()
            .Where(review => instrumentIds.Contains(review.InstrumentId))
            .GroupBy(review => review.InstrumentId)
            .Select(group => new InstrumentRatingSummary
            {
                InstrumentId = group.Key,
                ReviewCount = group.Count(),
                AverageRating = group.Average(review => (double)review.Rating)
            })
            .ToDictionaryAsync(summary => summary.InstrumentId);

        var studioRooms = await _context.StudioRooms
            .AsNoTracking()
            .OrderBy(room => room.Id)
            .Take(6)
            .ToListAsync();
        ViewBag.StudioShowcases = StudioShowcaseFactory.Create(studioRooms);

        return View(instruments);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    public IActionResult Terms()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
