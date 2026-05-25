namespace EventBookingPOE.Models
{
    public class DashboardViewModel
    {
        public int TotalVenues { get; set; }
        public int TotalEvents { get; set; }
        public int TotalBookings { get; set; }
        public int PendingBookings { get; set; }
        public List<Booking> RecentBookings { get; set; } = new List<Booking>();
        public List<Venue> FeaturedVenues { get; set; } = new List<Venue>();
        public List<Event> UpcomingEvents { get; set; } = new List<Event>();
    }

    public class ErrorViewModel
    {
        public string? RequestId { get; set; }
        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }
}