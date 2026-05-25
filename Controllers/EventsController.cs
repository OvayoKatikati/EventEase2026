using EventBookingPOE.Data;
using EventBookingPOE.Models;
using EventBookingPOE.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace EventBookingPOE.Controllers
{
    [Microsoft.AspNetCore.Authorization.Authorize]
    public class EventsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IBlobStorageService _blobService;
        private const string ContainerName = "eventimages"; // FIXED: removed hyphen

        public EventsController(ApplicationDbContext context, IBlobStorageService blobService)
        {
            _context = context;
            _blobService = blobService;
        }

        // GET: Events
        public async Task<IActionResult> Index(string? searchString, string? eventType, bool? upcomingOnly)
        {
            var query = _context.Events.AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                query = query.Where(e =>
                    e.Name.Contains(searchString) ||
                    (e.Description != null && e.Description.Contains(searchString))); // FIXED: null check
                ViewData["CurrentFilter"] = searchString;
            }

            if (!string.IsNullOrWhiteSpace(eventType))
            {
                query = query.Where(e => e.EventType == eventType);
                ViewData["CurrentEventType"] = eventType;
            }

            if (upcomingOnly == true)
            {
                query = query.Where(e => e.EventDate >= DateTime.Today);
                ViewData["UpcomingOnly"] = true;
            }

            ViewData["EventTypes"] = await _context.Events
                .Select(e => e.EventType)
                .Distinct()
                .ToListAsync();

            return View(await query.OrderBy(e => e.EventDate).ToListAsync()); // FIXED: Order by EventDate
        }

        // GET: Events/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var ev = await _context.Events
                .Include(e => e.Bookings)
                .ThenInclude(b => b.Venue)
                .FirstOrDefaultAsync(e => e.EventId == id);

            if (ev == null) return NotFound();
            return View(ev);
        }

        // GET: Events/Create
        public IActionResult Create() => View();

        // POST: Events/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Name,EventDate,StartTime,EndTime,Description,TicketPrice,MaxAttendees,EventType,IsActive")] Event ev,  // FIXED: removed EventId from Bind
            IFormFile? imageFile)
        {
            ModelState.Remove("ImageUrl");
            ModelState.Remove("Bookings");  // FIXED: Remove Bookings not Venue

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Please fill in all required fields correctly.";
                return View(ev);
            }

            if (imageFile != null && imageFile.Length > 0)
            {
                if (!IsValidImageFile(imageFile))
                {
                    TempData["ErrorMessage"] = "Only image files (jpg, png, gif, webp) are allowed.";
                    return View(ev);
                }
                ev.ImageUrl = await _blobService.UploadImageAsync(imageFile, ContainerName);
            }

            _context.Add(ev);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Event '{ev.Name}' created successfully.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Events/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var ev = await _context.Events.FindAsync(id);
            if (ev == null) return NotFound();
            return View(ev);
        }

        // POST: Events/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("EventId,Name,EventDate,StartTime,EndTime,Description,TicketPrice,MaxAttendees,EventType,IsActive,ImageUrl")] Event ev,
            IFormFile? imageFile)
        {
            if (id != ev.EventId) return NotFound();
            
            ModelState.Remove("Bookings");  // FIXED: Remove Bookings not Venue

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Please correct the errors and try again.";
                return View(ev);
            }

            try
            {
                if (imageFile != null && imageFile.Length > 0)
                {
                    if (!IsValidImageFile(imageFile))
                    {
                        TempData["ErrorMessage"] = "Only image files (jpg, png, gif, webp) are allowed.";
                        return View(ev);
                    }
                    if (!string.IsNullOrWhiteSpace(ev.ImageUrl))
                        await _blobService.DeleteImageAsync(ev.ImageUrl, ContainerName);

                    ev.ImageUrl = await _blobService.UploadImageAsync(imageFile, ContainerName);
                }

                _context.Update(ev);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Event '{ev.Name}' updated successfully.";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.Events.Any(e => e.EventId == ev.EventId))
                    return NotFound();
                throw;
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Events/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var ev = await _context.Events
                .Include(e => e.Bookings)
                .FirstOrDefaultAsync(e => e.EventId == id);
            if (ev == null) return NotFound();
            return View(ev);
        }

        // POST: Events/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var ev = await _context.Events
                .Include(e => e.Bookings)
                .FirstOrDefaultAsync(e => e.EventId == id);
                
            if (ev == null) return NotFound();

            // Check for active bookings (Pending or Confirmed)
            bool hasActiveBookings = ev.Bookings.Any(b => 
                b.Status == BookingStatus.Pending || 
                b.Status == BookingStatus.Confirmed);

            if (hasActiveBookings)
            {
                TempData["ErrorMessage"] = $"Cannot delete '{ev.Name}' because it has active bookings. Cancel or complete the bookings first.";
                return RedirectToAction(nameof(Index));
            }

            if (!string.IsNullOrWhiteSpace(ev.ImageUrl))
                await _blobService.DeleteImageAsync(ev.ImageUrl, ContainerName);

            _context.Events.Remove(ev);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Event '{ev.Name}' deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        private static bool IsValidImageFile(IFormFile file)
        {
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
            return allowed.Contains(Path.GetExtension(file.FileName).ToLowerInvariant());
        }

        private bool EventExists(int id)
        {
            return _context.Events.Any(e => e.EventId == id);
        }
    }
}