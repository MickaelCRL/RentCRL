using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using RentCRL.Application.Users;
using RentCRL.Domain.Users;
using RentCRL.Presentation.Addresses;
using System.Security.Claims;

namespace RentCRL.Presentation.Users
{
    public static class OwnerEndpoint
    {
        public const string OwnerRoute = "/owners";
        public const string OwnerByIdRoute = "/owners/{ownerId:guid}";

        public static void MapOwnerEndpoint(this IEndpointRouteBuilder app)
        {
            app.MapPost(OwnerRoute, CreateOwner)
            .RequireAuthorization()
            .WithName("CreateOwner");

            app.MapGet(OwnerByIdRoute, GetOwner)
            .RequireAuthorization()
            .WithName("GetOwner");

            app.MapPatch(OwnerByIdRoute, PatchOwner)
            .RequireAuthorization()
            .WithName("PatchOwner");
        }

        internal static async Task<IResult> GetOwner(Guid ownerId, IOwnerService ownerService, ClaimsPrincipal user)
        {
            var isOwnerEmailValid = await user.IsOwnerEmailMatchingAsync(ownerId, ownerService);
            if (!isOwnerEmailValid)
                return Results.Unauthorized();

            var result = await ownerService.GetOwnerByIdAsync(ownerId);

            if (result.IsSuccess)
                return Results.Ok(result.Value.ToOwnerModel());

            if (result.Error == UserErrors.CouldNotFindUserWithId)
                return Results.NotFound();

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }

        internal static async Task<IResult> PatchOwner(
            Guid ownerId,
            [FromBody] UpdateOwnerModel ownerModel,
            IOwnerService ownerService,
            IValidator<UpdateOwnerModel> validator,
            ClaimsPrincipal user
        )
        {
            var isOwnerEmailValid = await user.IsOwnerEmailMatchingAsync(ownerId, ownerService);
            if (!isOwnerEmailValid)
                return Results.Unauthorized();

            var validationResult = validator.Validate(ownerModel);
            if (!validationResult.IsValid)
                return Results.ValidationProblem(validationResult.ToDictionary());

            var result = await ownerService.UpdateOwnerAsync(
                ownerId,
                ownerModel.FirstName,
                ownerModel.LastName,
                ownerModel.PhoneNumber,
                ownerModel.Address.ToAddress(),
                OwnerExtensions.ToCompany(ownerModel.CompanyName, ownerModel.Siren, ownerModel.TradeRegisterCity)
            );

            if (result.IsSuccess)
                return Results.Ok(result.Value.ToOwnerModel());

            if (result.Error == UserErrors.CouldNotFindUserWithId)
                return Results.NotFound();

            if (result.Error == UserErrors.LegalIdentityLocked)
                return Results.Conflict(new { code = result.Error.Code });

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }

        internal static async Task<IResult> CreateOwner([FromBody] OwnerModel ownerModel, IOwnerService ownerService, IValidator<OwnerModel> validator, ClaimsPrincipal user)
        {
            var validationResult = validator.Validate(ownerModel);
            if (!validationResult.IsValid)
                return Results.ValidationProblem(validationResult.ToDictionary());

            var email = user.GetEmail();
            var auth0Id = user.GetAuth0Id();
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(auth0Id))
                return Results.Unauthorized();

            var result = await ownerService.CreateOwnerAsync(
                auth0Id,
                ownerModel.FirstName,
                ownerModel.LastName,
                email,
                ownerModel.PhoneNumber,
                ownerModel.Address.ToAddress(),
                OwnerExtensions.ToCompany(ownerModel.CompanyName, ownerModel.Siren, ownerModel.TradeRegisterCity)
            );

            if (result.IsSuccess)
            {
                var newOwner = result.Value.ToOwnerModel();
                return Results.Ok(newOwner);
            }

            if (result.Error == UserErrors.OwnerProfileAlreadyExists)
                return Results.Conflict();

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}
