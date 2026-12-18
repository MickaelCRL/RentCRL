using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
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
