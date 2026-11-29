using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace uy01.Models
{
    public class AppUserClaimsPrincipalFactory : UserClaimsPrincipalFactory<AppUser, AppRole>
    {
        public AppUserClaimsPrincipalFactory(
            UserManager<AppUser> userManager,
            RoleManager<AppRole> roleManager,
            IOptions<IdentityOptions> options)
            : base(userManager, roleManager, options)
        {
        }

        protected override async Task<ClaimsIdentity> GenerateClaimsAsync(AppUser user)
        {
            var identity = await base.GenerateClaimsAsync(user);
            identity.AddClaim(new Claim("FullName", user.FullName ?? ""));
            identity.AddClaim(new Claim("PhotoUrl", string.IsNullOrEmpty(user.PhotoUrl) ? "no-img.png" : user.PhotoUrl));
            if (user.ClassroomId.HasValue)
            {
                identity.AddClaim(new Claim("ClassroomId", user.ClassroomId.Value.ToString()));
            }
            return identity;
        }
    }
}
