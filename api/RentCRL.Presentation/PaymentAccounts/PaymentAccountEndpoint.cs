using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using RentCRL.Application.PaymentAccounts;
using RentCRL.Application.Users;
using RentCRL.Domain.PaymentAccounts;
using RentCRL.Domain.Results;
using RentCRL.Domain.Users;
using RentCRL.Presentation.Users;
using System.Security.Claims;

namespace RentCRL.Presentation.PaymentAccounts
{
    public static class PaymentAccountEndpoint
    {
        public const string PaymentAccountRoute = "/owners/{ownerId:guid}/payment-account";
        public const string OnboardingRoute = "/owners/{ownerId:guid}/payment-account/onboarding";

        public static void MapPaymentAccountEndpoint(this IEndpointRouteBuilder app)
        {
            app.MapGet(PaymentAccountRoute, GetPaymentAccount)
                .RequireAuthorization()
                .WithName("GetPaymentAccount");

            app.MapPost(OnboardingRoute, StartOnboarding)
                .RequireAuthorization()
                .WithName("StartPaymentAccountOnboarding");
        }

        internal static async Task<IResult> GetPaymentAccount(
            Guid ownerId,
            IOwnerService ownerService,
            IPaymentAccountService paymentAccountService,
            ClaimsPrincipal user
        )
        {
            var isOwnerEmailValid = await user.IsOwnerEmailMatchingAsync(ownerId, ownerService);
            if (!isOwnerEmailValid)
                return Results.Unauthorized();

            var result = await paymentAccountService.GetOverviewAsync(ownerId);

            if (result.IsSuccess)
                return Results.Ok(result.Value.ToModel());

            return ToErrorResult(result.Error);
        }

        internal static async Task<IResult> StartOnboarding(
            Guid ownerId,
            IOwnerService ownerService,
            IPaymentAccountService paymentAccountService,
            ClaimsPrincipal user
        )
        {
            var isOwnerEmailValid = await user.IsOwnerEmailMatchingAsync(ownerId, ownerService);
            if (!isOwnerEmailValid)
                return Results.Unauthorized();

            var result = await paymentAccountService.StartOnboardingAsync(ownerId);

            if (result.IsSuccess)
                return Results.Ok(new OnboardingLinkModel(result.Value));

            return ToErrorResult(result.Error);
        }

        private static IResult ToErrorResult(Error error)
        {
            if (error == UserErrors.CouldNotFindUserWithId)
                return Results.NotFound();

            if (error == PaymentAccountErrors.PaymentProviderUnavailable)
                return Results.Problem(statusCode: StatusCodes.Status502BadGateway);

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}
