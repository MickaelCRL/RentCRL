using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.AspNetCore.Routing;
using RentCRL.Application.Users;
using RentCRL.Domain.Users;

namespace RentCRL.Presentation.Users
{
    public static class UserEndpoint
    {
        public const string UserRoute = "/users";

        public static void MapUserEndpoint(this IEndpointRouteBuilder app)
        {
            app.MapGet(UserRoute, GetUser)
            .RequireAuthorization()
            .WithName("GetUser");

            app.MapPost(UserRoute, CreateUser)
            .RequireAuthorization()
            .WithName("CreateUser");
        }

        internal static async Task<IResult> CreateUser(
            [FromBody] CreateUserModel userModel,
            IUserService userService,
            IValidator<CreateUserModel> validator,
            ClaimsPrincipal user
        )
        {
            var validationResult = validator.Validate(userModel);
            if (!validationResult.IsValid)
                return Results.ValidationProblem(validationResult.ToDictionary());

            var email = user.GetEmail();
            var auth0Id = user.GetAuth0Id();
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(auth0Id))
                return Results.Unauthorized();

            var result = await userService.CreateUserAsync(auth0Id, userModel.FirstName, userModel.LastName, email, userModel.PhoneNumber);

            if (result.IsSuccess)
                return Results.Ok(result.Value.ToModel());

            if (result.Error == UserErrors.EmailAlreadyExists)
                return Results.Conflict();

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }

        internal static async Task<IResult> GetUser(IUserService userService, ClaimsPrincipal user)
        {
            var email = user.GetEmail();
            if (string.IsNullOrWhiteSpace(email))
                return Results.Unauthorized();

            var result = await userService.GetUserByEmailAsync(email);

            if (result.IsSuccess)
            {
                var newUser= result.Value.ToModel();
                return Results.Ok(newUser);
            }

            if (result.Error == UserErrors.CouldNotFindUserWithEmail)
                return Results.NotFound();

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}
