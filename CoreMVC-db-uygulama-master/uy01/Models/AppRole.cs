using Microsoft.AspNetCore.Identity;

namespace uy01.Models
{
    public class AppRole : IdentityRole
    {
        public string? Description { get; set; }
    }
}
