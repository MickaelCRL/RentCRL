using RentCRL.Application.Users;
using System.Security.Claims;

namespace RentCRL.Presentation.Users
{
    public static class ClaimsPrincipalExtensions
    {
        // Added by the Auth0 post-login Action. Auth0 may silently drop a custom claim whose name is not a URL.
        public const string EmailVerifiedClaim = "https://rentcrl/email_verified";

        public static string GetEmail(this ClaimsPrincipal user)
        {
            return user.FindFirstValue(ClaimTypes.Email);
        }

        // False when Auth0 does not send the claim: the email then proves nothing
        public static bool IsEmailVerified(this ClaimsPrincipal user)
        {
            return bool.TryParse(user.FindFirstValue(EmailVerifiedClaim), out var isVerified) && isVerified;
        }

        public static string GetAuth0Id(this ClaimsPrincipal user)
        {
            return user.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        public static async Task<bool> IsOwnerEmailMatchingAsync(this ClaimsPrincipal user, Guid ownerId, IOwnerService ownerService)
        {
            var result = await ownerService.GetOwnerByIdAsync(ownerId);
            if (!result.IsSuccess) return false;

            var emailFromOwner = result.Value.Email;
            var emailFromClaimsPrincipal = user.GetEmail();

            return emailFromOwner == emailFromClaimsPrincipal;
        }

        public static async Task<bool> IsTenantEmailMatchingAsync(this ClaimsPrincipal user, Guid tenantId, ITenantService tenantService)
        {
            var result = await tenantService.GetTenantByIdAsync(tenantId);
            if (!result.IsSuccess) return false;

            var emailFromTenant = result.Value.Email;
            var emailFromClaimsPrincipal = user.GetEmail();

            return emailFromTenant == emailFromClaimsPrincipal;
        }
    }
}
