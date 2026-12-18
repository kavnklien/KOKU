using System.Security.Claims;
using ANQS.COMP019.Web.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace ANQS.COMP019.Web.Data
{
    public class ApplicationUserClaimsPrincipalFactory(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IOptions<IdentityOptions> optionsAccessor)
        : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>(
            userManager,
            roleManager,
            optionsAccessor)
    {
        protected override async Task<ClaimsIdentity> GenerateClaimsAsync(
            ApplicationUser user)
        {
            var identity = await base.GenerateClaimsAsync(user);

            identity.AddClaim(new Claim(
                "AccountStatus",
                user.AccountStatus.ToUpperInvariant()));

            identity.AddClaim(new Claim(
                "IsApproved",
                user.IsApproved ? bool.TrueString : bool.FalseString));

            identity.AddClaim(new Claim(
                "MustChangePassword",
                user.MustChangePassword ? bool.TrueString : bool.FalseString));

            return identity;
        }
    }
}