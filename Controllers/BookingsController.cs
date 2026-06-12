using EventBookingPOE.Data;
using EventBookingPOE.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace EventBookingPOE.Controllers
{
    [Microsoft.AspNetCore.Authorization.Authorize]
    public class BookingsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public BookingsController(ApplicationDbContext context)
        {
            _context = context;
        }

       public async Task<IActionResult> Index(
    string? searchTerm,
    string? eventType,
    DateTime? dateFrom,
    DateTime? dateTo,
    bool? availableVenuesOnly)
{
    ViewBag.SearchTerm = searchTerm;
    ViewBag.EventType = eventType;
    ViewBag.DateFrom = dateFrom?.ToString("yyyy-MM-dd");
    ViewBag.DateTo = dateTo?.ToString("yyyy-MM-dd");
    ViewBag.AvailableVenuesOnly = availableVenuesOnly;

    // Populate event type dropdown for the filter
    ViewBag.EventTypes = await _context.Events
        .Where(e => e.EventType != null)
        .Select(e => e.EventType)
        .Distinct()
        .OrderBy(t => t)
        .ToListAsync();

    IQueryable<BookingViewModel> query = _context.BookingDetails;

    // Search by BookingId or Event Name
    if (!string.IsNullOrWhiteSpace(searchTerm))
    {
        bool isNumeric = int.TryParse(searchTerm.Trim(), out int bookingId);
        query = query.Where(b =>
            (isNumeric && b.BookingId == bookingId) ||
            b.EventName.Contains(searchTerm));
    }

    // Filter by Event Type
    if (!string.IsNullOrWhiteSpace(eventType))
    {
        query = query.Where(b => b.EventName != null);
        // We filter through the Events table join
        var eventIds = await _context.Events
            .Where(e => e.EventType == eventType)
            .Select(e => e.EventId)
            .ToListAsync();
        query = query.Where(b => eventIds.Contains(b.EventId));
    }

    // Filter by Date Range
    if (dateFrom.HasValue)
        query = query.Where(b => b.BookingDate >= dateFrom.Value);

    if (dateTo.HasValue)
        query = query.Where(b => b.BookingDate <= dateTo.Value);

    // Filter by Venue Availability
    if (availableVenuesOnly == true)
    {
        var availableVenueIds = await _context.Venues
            .Where(v => v.IsAvailable)
            .Select(v => v.VenueId)
            .ToListAsync();
        query = query.Where(b => availableVenueIds.Contains(b.VenueId));
    }

    return View(await query.ToListAsync());
}

        // GET: Bookings Details
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var booking = await _context.BookingDetails
                .FirstOrDefaultAsync(b => b.BookingId == id);
            if (booking == null) return NotFound();
            return View(booking);
        }

        public async Task<IActionResult> Create(int? venueId, int? eventId)
        {
            await PopulateDropDownsAsync(venueId, eventId);
            return View();
        }

        // FIXED: POST: Bookings/Create - Include ALL required fields
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("EventId,VenueId,BookingDate,ClientName,ClientEmail,PhoneNumber,NumberOfAttendees,SpecialRequests")] Booking booking)
        {
            ModelState.Remove("Event");
            ModelState.Remove("Venue");

            // Validate required fields
            if (string.IsNullOrWhiteSpace(booking.ClientName))
            {
                ModelState.AddModelError("ClientName", "Client name is required");
            }
            if (string.IsNullOrWhiteSpace(booking.ClientEmail))
            {
                ModelState.AddModelError("ClientEmail", "Client email is required");
            }
            if (booking.NumberOfAttendees <= 0)
            {
                ModelState.AddModelError("NumberOfAttendees", "Number of attendees must be greater than 0");
            }

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Please fill in all required fields correctly.";
                await PopulateDropDownsAsync(booking.VenueId, booking.EventId);
                return View(booking);
            }

            //: double-booking prevention
            bool isDoubleBooked = await _context.Bookings.AnyAsync(b =>
                b.VenueId == booking.VenueId &&
                b.BookingDate.Date == booking.BookingDate.Date &&
                b.Status != BookingStatus.Cancelled);

            if (isDoubleBooked)
            {
                TempData["ErrorMessage"] = "This venue is already booked on the selected date. Please choose a different date or venue.";
                await PopulateDropDownsAsync(booking.VenueId, booking.EventId);
                return View(booking);
            }

            // Setting default values
            booking.Status = BookingStatus.Pending;
            booking.CreatedAt = DateTime.UtcNow;
            booking.TotalAmount = await CalculateTotalAmount(booking);

            _context.Add(booking);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Booking #{booking.BookingId} created successfully.";
            return RedirectToAction(nameof(Index));

        }

        // Helper method to calculate total amount
        private async Task<decimal> CalculateTotalAmount(Booking booking)
        {
            var venue = await _context.Venues.FindAsync(booking.VenueId);
            var eventItem = await _context.Events.FindAsync(booking.EventId);
            
            decimal total = 0;
            if (venue != null) total += venue.PricePerDay;
            if (eventItem != null) total += eventItem.TicketPrice * booking.NumberOfAttendees;
            
            return total;
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null) return NotFound();
            await PopulateDropDownsAsync(booking.VenueId, booking.EventId);
            return View(booking);
        }

        // FIXED: POST: Bookings/Edit - Include ALL fields
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("BookingId,EventId,VenueId,BookingDate,ClientName,ClientEmail,PhoneNumber,NumberOfAttendees,SpecialRequests,Status")] Booking booking)
        {
            if (id != booking.BookingId) return NotFound();
            ModelState.Remove("Event");
            ModelState.Remove("Venue");

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Please correct the errors and try again.";
                await PopulateDropDownsAsync(booking.VenueId, booking.EventId);
                return View(booking);
            }

            bool isDoubleBooked = await _context.Bookings.AnyAsync(b =>
                b.VenueId == booking.VenueId &&
                b.BookingDate.Date == booking.BookingDate.Date &&
                b.BookingId != booking.BookingId &&
                b.Status != BookingStatus.Cancelled);

            if (isDoubleBooked)
            {
                TempData["ErrorMessage"] = "This venue is already booked on the selected date. Please choose a different date or venue.";
                await PopulateDropDownsAsync(booking.VenueId, booking.EventId);
                return View(booking);
            }

            try
            {
                _context.Update(booking);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Booking #{booking.BookingId} updated successfully.";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!BookingExists(booking.BookingId)) return NotFound();
                throw;
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Bookings/Delete
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var booking = await _context.BookingDetails
                .FirstOrDefaultAsync(b => b.BookingId == id);
            if (booking == null) return NotFound();
            return View(booking);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking != null)
            {
                _context.Bookings.Remove(booking);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Booking deleted successfully.";
            }
            return RedirectToAction(nameof(Index));
        }

        private bool BookingExists(int id)
        {
            return _context.Bookings.Any(e => e.BookingId == id);
        }

        private async Task PopulateDropDownsAsync(int? selectedVenue = null, int? selectedEvent = null)
        {
            ViewData["VenueId"] = new SelectList(
                await _context.Venues.Where(v => v.IsAvailable).OrderBy(v => v.Name).ToListAsync(),
                "VenueId", "Name", selectedVenue);
            ViewData["EventId"] = new SelectList(
                await _context.Events.Where(e => e.IsActive).OrderBy(e => e.Name).ToListAsync(),
                "EventId", "Name", selectedEvent);
            ViewData["StatusOptions"] = Enum.GetValues(typeof(BookingStatus))
                .Cast<BookingStatus>()
                .Select(s => new SelectListItem { Value = s.ToString(), Text = s.ToString() });
        }
    }
}