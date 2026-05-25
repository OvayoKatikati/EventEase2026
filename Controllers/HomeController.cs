using EventBookingPOE.Data;
using EventBookingPOE.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace EventBookingPOE.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<HomeController> _logger;

        public HomeController(ApplicationDbContext context, ILogger<HomeController> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            var stats = new DashboardViewModel
            {
                TotalVenues = await _context.Venues.CountAsync(),
                TotalEvents = await _context.Events.CountAsync(),
                TotalBookings = await _context.Bookings.CountAsync(),
                PendingBookings = await _context.Bookings.CountAsync(b => b.Status == BookingStatus.Pending),
                RecentBookings = await _context.Bookings
                    .Include(b => b.Venue)
                    .Include(b => b.Event)
                    .OrderByDescending(b => b.CreatedAt)
                    .Take(5)
                    .ToListAsync(),
                FeaturedVenues = await _context.Venues
                    .Where(v => v.IsAvailable)
                    .Take(3)
                    .ToListAsync(),
                UpcomingEvents = await _context.Events
                    .Where(e => e.IsActive && e.EventDate >= DateTime.Today)
                    .OrderBy(e => e.EventDate)
                    .Take(4)
                    .ToListAsync()
            };
            return View(stats);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}