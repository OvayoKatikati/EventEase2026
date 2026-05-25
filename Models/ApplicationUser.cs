using Microsoft.AspNetCore.Identity;

namespace EventBookingPOE.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string? FullName { get; set; }
    }
}