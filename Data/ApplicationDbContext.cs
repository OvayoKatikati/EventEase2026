using EventBookingPOE.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EventBookingPOE.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<Venue> Venues { get; set; }
        public DbSet<Event> Events { get; set; }
        public DbSet<Booking> Bookings { get; set; } 
        public DbSet<BookingViewModel> BookingDetails { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);

    // Map BookingViewModel to the SQL view (keyless  read only)
    modelBuilder.Entity<BookingViewModel>(entity =>
    {
        entity.HasNoKey();
        entity.ToView("vw_BookingDetails");
    });

    // Unique constraint: prevents double booking a venue on the same date
    modelBuilder.Entity<Booking>()
        .HasIndex(b => new { b.VenueId, b.BookingDate })
        .IsUnique()
        .HasDatabaseName("UQ_Booking_Venue_Date");

    modelBuilder.Entity<Venue>(entity =>
    {
        entity.HasKey(v => v.VenueId);
        entity.Property(v => v.Name).IsRequired().HasMaxLength(150);
        entity.Property(v => v.Location).IsRequired().HasMaxLength(250);
        entity.Property(v => v.PricePerDay).HasColumnType("decimal(18,2)");
    });

    modelBuilder.Entity<Event>(entity =>
    {
        entity.HasKey(e => e.EventId);
        entity.Property(e => e.Name).IsRequired().HasMaxLength(150);
        entity.Property(e => e.TicketPrice).HasColumnType("decimal(18,2)");
    });

    modelBuilder.Entity<Booking>(entity =>
    {
        entity.HasKey(b => b.BookingId);
        entity.Property(b => b.TotalAmount).HasColumnType("decimal(18,2)");

        entity.HasOne(b => b.Venue)
            .WithMany(v => v.Bookings)
            .HasForeignKey(b => b.VenueId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(b => b.Event)
            .WithMany(e => e.Bookings)
            .HasForeignKey(b => b.EventId)
            .OnDelete(DeleteBehavior.Restrict);
    });

    
            // Seed Venues
            modelBuilder.Entity<Venue>().HasData(
                new Venue { VenueId = 1, Name = "The Grand Ballroom", Location = "123 Main Street, Johannesburg, 2001", Capacity = 500, Description = "An elegant ballroom with chandeliers.", ImageUrl = "https://images.unsplash.com/photo-1519167758481-83f550bb49b3?w=800", PricePerDay = 25000, IsAvailable = true },
                new Venue { VenueId = 2, Name = "Sunset Rooftop Terrace", Location = "56 Harbor Road, Cape Town, 8001", Capacity = 150, Description = "A stunning open-air rooftop.", ImageUrl = "https://images.unsplash.com/photo-1566073771259-6a8506099945?w=800", PricePerDay = 12000, IsAvailable = true },
                new Venue { VenueId = 3, Name = "Innovation Hub Conference Centre", Location = "789 Tech Park, Pretoria, 0002", Capacity = 300, Description = "State-of-the-art conference facility.", ImageUrl = "https://images.unsplash.com/photo-1511578314322-379afb476865?w=800", PricePerDay = 18000, IsAvailable = true },
                new Venue { VenueId = 4, Name = "Vineyard Estate", Location = "22 Valley Road, Stellenbosch, 7600", Capacity = 200, Description = "A picturesque wine estate.", ImageUrl = "https://images.unsplash.com/photo-1464366400600-7168b8af9bc3?w=800", PricePerDay = 20000, IsAvailable = true },
                new Venue { VenueId = 5, Name = "Urban Loft Studios", Location = "34 Maboneng Precinct, Johannesburg, 2094", Capacity = 100, Description = "Industrial-chic loft space.", ImageUrl = "https://images.unsplash.com/photo-1497366216548-37526070297c?w=800", PricePerDay = 8500, IsAvailable = true }
            );

            // Seed Events
            modelBuilder.Entity<Event>().HasData(
                new Event { EventId = 1, Name = "Tech Innovators Summit 2025", Description = "Annual gathering of tech entrepreneurs.", EventDate = new DateTime(2025, 8, 15), StartTime = new TimeSpan(8, 0, 0), EndTime = new TimeSpan(18, 0, 0), EventType = "Conference", ImageUrl = "https://images.unsplash.com/photo-1540575467063-178a50c2df87?w=800", MaxAttendees = 300, TicketPrice = 1500, IsActive = true },
                new Event { EventId = 2, Name = "Elegance Wedding Expo", Description = "South Africa's premier wedding showcase.", EventDate = new DateTime(2025, 9, 6), StartTime = new TimeSpan(10, 0, 0), EndTime = new TimeSpan(20, 0, 0), EventType = "Exhibition", ImageUrl = "https://images.unsplash.com/photo-1519741497674-611481863552?w=800", MaxAttendees = 500, TicketPrice = 350, IsActive = true },
                new Event { EventId = 3, Name = "Corporate Leadership Masterclass", Description = "Full-day masterclass with executive coaches.", EventDate = new DateTime(2025, 7, 22), StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(17, 0, 0), EventType = "Workshop", ImageUrl = "https://images.unsplash.com/photo-1517245386807-bb43f82c33c4?w=800", MaxAttendees = 80, TicketPrice = 2500, IsActive = true },
                new Event { EventId = 4, Name = "Jazz Under the Stars", Description = "Outdoor jazz performances.", EventDate = new DateTime(2025, 10, 18), StartTime = new TimeSpan(18, 30, 0), EndTime = new TimeSpan(23, 0, 0), EventType = "Concert", ImageUrl = "https://images.unsplash.com/photo-1415201364774-f6f0bb35f28f?w=800", MaxAttendees = 150, TicketPrice = 800, IsActive = true },
                new Event { EventId = 5, Name = "Startup Pitch Night", Description = "Startups pitch to investors.", EventDate = new DateTime(2025, 8, 29), StartTime = new TimeSpan(17, 0, 0), EndTime = new TimeSpan(21, 30, 0), EventType = "Networking", ImageUrl = "https://images.unsplash.com/photo-1559136555-9303baea8ebd?w=800", MaxAttendees = 120, TicketPrice = 500, IsActive = true }
            );
        }
    }
}