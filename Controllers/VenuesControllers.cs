using EventBookingPOE.Data;
using EventBookingPOE.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EventBookingPOE.Services;

namespace EventBookingPOE.Controllers
{
    [Microsoft.AspNetCore.Authorization.Authorize]
    public class VenuesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IBlobStorageService _blobService;
        private const string ContainerName = "venueimages"; // FIXED: removed hyphen

        public VenuesController(ApplicationDbContext context, IBlobStorageService blobService)
        {
            _context = context;
            _blobService = blobService;
        }

        public async Task<IActionResult> Index(string? searchString, bool? availableOnly)
        {
            var query = _context.Venues.AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                query = query.Where(v => v.Name.Contains(searchString) ||
                    v.Location.Contains(searchString));
                ViewData["CurrentFilter"] = searchString;
            }

            if (availableOnly == true)
            {
                query = query.Where(v => v.IsAvailable);
                ViewData["AvailableOnly"] = true;
            }

            return View(await query.OrderBy(v => v.Name).ToListAsync());
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var venue = await _context.Venues
                .Include(v => v.Bookings)
                    .ThenInclude(b => b.Event)
                .FirstOrDefaultAsync(v => v.VenueId == id);
            if (venue == null) return NotFound();
            return View(venue);
        }

        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Name,Location,Capacity,Description,PricePerDay,IsAvailable")] Venue venue,  // FIXED: Use Name not VenueName
            IFormFile? imageFile)
        {
            ModelState.Remove("ImageUrl");
            ModelState.Remove("Bookings");

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Please fill in all required fields correctly.";
                return View(venue);
            }

            if (imageFile != null && imageFile.Length > 0)
            {
                if (!IsValidImageFile(imageFile))
                {
                    TempData["ErrorMessage"] = "Only image files (jpg, png, gif, webp) are allowed.";
                    return View(venue);
                }
                venue.ImageUrl = await _blobService.UploadImageAsync(imageFile, ContainerName);
            }

            _context.Add(venue);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Venue '{venue.Name}' created successfully.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var venue = await _context.Venues.FindAsync(id);
            if (venue == null) return NotFound();
            return View(venue);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("VenueId,Name,Location,Capacity,Description,PricePerDay,IsAvailable,ImageUrl")] Venue venue,  // FIXED: Use Name
            IFormFile? imageFile)
        {
            if (id != venue.VenueId) return NotFound();
            
            ModelState.Remove("Bookings");

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Please correct the errors and try again.";
                return View(venue);
            }

            try
            {
                if (imageFile != null && imageFile.Length > 0)
                {
                    if (!IsValidImageFile(imageFile))
                    {
                        TempData["ErrorMessage"] = "Only image files (jpg, png, gif, webp) are allowed.";
                        return View(venue);
                    }
                    
                    // Delete old image if exists
                    if (!string.IsNullOrWhiteSpace(venue.ImageUrl))
                        await _blobService.DeleteImageAsync(venue.ImageUrl, ContainerName);

                    venue.ImageUrl = await _blobService.UploadImageAsync(imageFile, ContainerName);
                }

                _context.Update(venue);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Venue '{venue.Name}' updated successfully.";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!VenueExists(venue.VenueId)) return NotFound();
                throw;
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var venue = await _context.Venues
                .Include(v => v.Bookings)
                .FirstOrDefaultAsync(v => v.VenueId == id);

            if (venue == null) return NotFound();
            return View(venue);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var venue = await _context.Venues
                .Include(v => v.Bookings)
                .FirstOrDefaultAsync(v => v.VenueId == id);
                
            if (venue == null) return NotFound();

            // Check for active bookings (Pending or Confirmed)
            bool hasActiveBookings = venue.Bookings.Any(b => 
                b.Status == BookingStatus.Pending || 
                b.Status == BookingStatus.Confirmed);

            if (hasActiveBookings)
            {
                TempData["ErrorMessage"] = $"Cannot delete '{venue.Name}' because it has active bookings. Cancel or complete the bookings first.";
                return RedirectToAction(nameof(Index));
            }

            // Delete image from blob storage
            if (!string.IsNullOrWhiteSpace(venue.ImageUrl))
                await _blobService.DeleteImageAsync(venue.ImageUrl, ContainerName);

            _context.Venues.Remove(venue);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Venue '{venue.Name}' deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        private bool VenueExists(int id)
        {
            return _context.Venues.Any(e => e.VenueId == id);
        }

        private static bool IsValidImageFile(IFormFile file)
        {
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            return allowed.Contains(extension);
        }
    }
}