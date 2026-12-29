using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using RentCRL.Application.Properties;
using RentCRL.Application.Users;
using RentCRL.Domain.Properties;
using RentCRL.Presentation.Addresses;
using RentCRL.Presentation.Users;
using System.Security.Claims;

namespace RentCRL.Presentation.Properties
{
    public static class PropertyEndpoint
    {
        public const string PropertiesRoute = "/owners/{ownerId:guid}/properties";
        public const string PropertyRoute = "/owners/{ownerId:guid}/properties/{propertyId:guid}";

        public static void MapPropertyEndpoint(this IEndpointRouteBuilder app)
        {
            app.MapPost(PropertiesRoute, CreateProperty)
                .RequireAuthorization()
                .WithName("CreateProperty");

            app.MapGet(PropertiesRoute, GetProperties)
                .RequireAuthorization()
                .WithName("GetProperties");

            app.MapDelete(PropertyRoute, DeleteProperty)
                .RequireAuthorization()
                .WithName("DeleteProperty");

            app.MapGet(PropertyRoute, GetProperty)
               .RequireAuthorization()
               .WithName("GetProperty");

            app.MapPatch(PropertyRoute, PatchProperty)
               .RequireAuthorization()
               .WithName("PatchProperty");
        }

        internal static async Task<IResult> PatchProperty(
           Guid ownerId,
           Guid propertyId,
           PropertyModel propertyModel,
           IOwnerService ownerService,
           IPropertyService propertyService,
           IValidator<PropertyModel> validator,
           ClaimsPrincipal user
        )
        {
            var isOwnerEmailValid = await user.IsOwnerEmailMatchingAsync(ownerId, ownerService);
            if (!isOwnerEmailValid)
                return Results.Unauthorized();

            var validationResult = validator.Validate(propertyModel);
            if (!validationResult.IsValid)
                return Results.ValidationProblem(validationResult.ToDictionary());

            var propertyResult = await propertyService.GetPropertyByIdAsync(propertyId);
            if (propertyResult.IsSuccess)
            {
                if (propertyResult.Value.OwnerId != ownerId)
                    return Results.Forbid();
            }
            else
            {
                if (propertyResult.Error == PropertyErrors.CouldNotFoundPropertyById)
                    return Results.NotFound();
                return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
            }

            var result = await propertyService.UpdatePropertyAsync(
                propertyId,
                propertyModel.Name,
                propertyModel.Surface,
                propertyModel.Status,
                propertyModel.Address.ToAddress()
            );

            if (result.IsSuccess)
            {
                var property = result.Value.ToModel();
                return Results.Ok(property);
            }

            if (result.Error == PropertyErrors.CouldNotFoundPropertyById)
                return Results.NotFound();

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }

        internal static async Task<IResult> GetProperty(
            Guid ownerId,
            Guid propertyId,
            IOwnerService ownerService,
            IPropertyService propertyService,
            ClaimsPrincipal user
        )
        {
            var isOwnerEmailValid = await user.IsOwnerEmailMatchingAsync(ownerId, ownerService);
            if (!isOwnerEmailValid)
                return Results.Unauthorized();

            var result = await propertyService.GetPropertyByIdAsync(propertyId);

            if (result.IsSuccess)
            {
                if (result.Value.OwnerId != ownerId)
                    return Results.Forbid();

                var property = result.Value.ToModel();
                return Results.Ok(property);
            }

            if (result.Error == PropertyErrors.CouldNotFoundPropertyById)
                return Results.NotFound();

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }

        internal static async Task<IResult> DeleteProperty(
            Guid ownerId,
            Guid propertyId,
            IOwnerService ownerService,
            IPropertyService propertyService,
            ClaimsPrincipal user
        )
        {
            var isOwnerEmailValid = await user.IsOwnerEmailMatchingAsync(ownerId, ownerService);
            if (!isOwnerEmailValid)
                return Results.Unauthorized();

            var propertyResult = await propertyService.GetPropertyByIdAsync(propertyId);
            if (propertyResult.IsSuccess)
            {
                if (propertyResult.Value.OwnerId != ownerId)
                    return Results.Forbid();
            }
            else
            {
                if (propertyResult.Error == PropertyErrors.CouldNotFoundPropertyById)
                    return Results.NotFound();
                return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
            }

            var result = await propertyService.DeletePropertyByIdAsync(propertyId);

            if (result.IsSuccess)
                return Results.NoContent();

            if (result.Error == PropertyErrors.PropertyHasContracts)
                return Results.Conflict(new { code = result.Error.Code });

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }

        internal static async Task<IResult> GetProperties(
            Guid ownerId,
            IOwnerService ownerService,
            IPropertyService propertyService,
            ClaimsPrincipal user
        )
        {
            var isOwnerEmailValid = await user.IsOwnerEmailMatchingAsync(ownerId, ownerService);
            if (!isOwnerEmailValid)
                return Results.Unauthorized();

            var result = await propertyService.GetPropertiesByOwnerIdAsync(ownerId);

            if (result.IsSuccess)
            {
                var properties = result.Value.Select(property => property.ToModel()).ToList();
                return Results.Ok(properties);
            }

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }

        internal static async Task<IResult> CreateProperty(
            [FromBody] PropertyModel propertyModel,
            Guid ownerId,
            IPropertyService propertyService,
            IOwnerService ownerService,
            IValidator<PropertyModel> validator,
            ClaimsPrincipal user
        )
        {
            var validationResult = validator.Validate(propertyModel);
            if (!validationResult.IsValid)
                return Results.ValidationProblem(validationResult.ToDictionary());

            var isOwnerEmailValid = await user.IsOwnerEmailMatchingAsync(ownerId, ownerService);
            if (!isOwnerEmailValid)
                return Results.Unauthorized();

            var result = await propertyService.CreatePropertyAsync(
                propertyModel.Name,
                propertyModel.Surface,
                propertyModel.Status,
                propertyModel.Address.ToAddress(),
                ownerId
            );

            if (result.IsSuccess)
            {
                var newProperty = result.Value.ToModel();
                return Results.Ok(newProperty);
            }

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}
