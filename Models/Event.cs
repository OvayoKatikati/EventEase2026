using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventBookingPOE.Models
{
    public class Event
    {
        [Key]
        public int EventId { get; set; }

        [Required(ErrorMessage = "Event name is required.")]
        [StringLength(150)]
        [Display(Name = "Event Name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Event date is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Event Date")]
        public DateTime EventDate { get; set; }

        [Required(ErrorMessage = "Start time is required.")]
        [DataType(DataType.Time)]
        [Display(Name = "Start Time")]
        public TimeSpan StartTime { get; set; }

        [Required(ErrorMessage = "End time is required.")]
        [DataType(DataType.Time)]
        [Display(Name = "End Time")]
        public TimeSpan EndTime { get; set; }

        [Required(ErrorMessage = "Event type is required.")]
        [StringLength(100)]
        [Display(Name = "Event Type")]
        public string EventType { get; set; } = string.Empty;

        [Display(Name = "Image URL")]
        [StringLength(500)]
        public string? ImageUrl { get; set; }

        [Required(ErrorMessage = "Maximum attendees is required.")]
        [Range(1, 100000)]
        [Display(Name = "Max Attendees")]
        public int MaxAttendees { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Range(0, 9999999)]
        [Display(Name = "Ticket Price (R)")]
        public decimal TicketPrice { get; set; }

        public bool IsActive { get; set; } = true;

        // Navigation property
        public ICollection<Booking> Bookings { get; set; } = new List<Booking>();

        // Computed display helpers
        [NotMapped]
        public string FormattedDate => EventDate.ToString("dd MMM yyyy");

        [NotMapped]
        public string TimeRange =>
            $"{DateTime.Today.Add(StartTime):hh:mm tt} – {DateTime.Today.Add(EndTime):hh:mm tt}";
    }
}