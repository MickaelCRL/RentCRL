using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using RentCRL.Application.Users;
using RentCRL.Domain.Users;
using System.Security.Claims;

namespace RentCRL.Presentation.Users
{
    public static class TenantEndpoint
    {
        public const string OwnerTenantsRoute = "/owners/{ownerId:guid}/tenants";
        public const string TenantByIdRoute = "/tenants/{tenantId:guid}";

        public static void MapTenantEndpoint(this IEndpointRouteBuilder app)
        {
            app.MapGet(OwnerTenantsRoute, GetTenantsByOwner)
                .RequireAuthorization()
                .WithName("GetTenantsByOwner");

            app.MapPatch(TenantByIdRoute, PatchTenant)
                .RequireAuthorization()
                .WithName("PatchTenant");
        }

        internal static async Task<IResult> PatchTenant(
            Guid tenantId,
            [FromBody] UpdateTenantModel tenantModel,
            ITenantService tenantService,
            IValidator<UpdateTenantModel> validator,
            ClaimsPrincipal user
        )
        {
            var isTenantEmailValid = await user.IsTenantEmailMatchingAsync(tenantId, tenantService);
            if (!isTenantEmailValid)
                return Results.Unauthorized();

            var validationResult = validator.Validate(tenantModel);
            if (!validationResult.IsValid)
                return Results.ValidationProblem(validationResult.ToDictionary());

            var result = await tenantService.UpdateTenantAsync(
                tenantId,
                tenantModel.FirstName,
                tenantModel.LastName,
                tenantModel.PhoneNumber
            );

            if (result.IsSuccess)
                return Results.Ok(result.Value.ToModel());

            if (result.Error == UserErrors.CouldNotFindUserWithId)
                return Results.NotFound();

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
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
