using Microsoft.AspNetCore.Identity;

namespace Registration.Web.Domain;

public class ApplicationUser : IdentityUser
{
    public string? FullName { get; set; }
}
