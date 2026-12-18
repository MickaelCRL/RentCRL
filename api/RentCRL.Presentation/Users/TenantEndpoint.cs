using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using RentCRL.Application.Users;
using System.Security.Claims;

namespace RentCRL.Presentation.Users
{
    public static class TenantEndpoint
    {
        public const string OwnerTenantsRoute = "/owners/{ownerId:guid}/tenants";

        public static void MapTenantEndpoint(this IEndpointRouteBuilder app)
        {
            app.MapGet(OwnerTenantsRoute, GetTenantsByOwner)
                .RequireAuthorization()
                .WithName("GetTenantsByOwner");
        }

        internal static async Task<IResult> GetTenantsByOwner(
            Guid ownerId,
            IOwnerService ownerService,
            ITenantService tenantService,
            ClaimsPrincipal user
        )
        {
            var isOwnerEmailValid = await user.IsOwnerEmailMatchingAsync(ownerId, ownerService);
            if (!isOwnerEmailValid)
                return Results.Unauthorized();

            var result = await tenantService.GetTenantsByOwnerIdAsync(ownerId);

            if (result.IsSuccess)
            {
                var tenants = result.Value.Select(tenant => tenant.ToTenantModel()).ToList();
                return Results.Ok(tenants);
            }

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}
