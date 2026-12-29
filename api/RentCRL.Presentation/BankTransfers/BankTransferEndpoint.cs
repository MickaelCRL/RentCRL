using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using RentCRL.Application.BankTransfers;
using RentCRL.Application.Users;
using RentCRL.Domain.BankTransfers;
using RentCRL.Domain.PaymentAccounts;
using RentCRL.Presentation.Users;
using System.Security.Claims;

namespace RentCRL.Presentation.BankTransfers
{
    public static class BankTransferEndpoint
    {
        public const string BankTransfersRoute = "/owners/{ownerId:guid}/bank-transfers";
        public const string ReviewRoute = "/owners/{ownerId:guid}/bank-transfers/{bankTransferId:guid}/review";
        public const string StripeWebhookRoute = "/webhooks/stripe";

        public static void MapBankTransferEndpoint(this IEndpointRouteBuilder app)
        {
            app.MapGet(BankTransfersRoute, GetBankTransfers)
                .RequireAuthorization()
                .WithName("GetBankTransfers");

            app.MapPost(ReviewRoute, ReviewBankTransfer)
                .RequireAuthorization()
                .WithName("ReviewBankTransfer");

            // Called by Stripe, which has no user session: the signature of the message is checked instead
            app.MapPost(StripeWebhookRoute, ReceiveStripeNotification)
                .AllowAnonymous()
                .WithName("ReceiveStripeNotification");
        }

        internal static async Task<IResult> GetBankTransfers(
            Guid ownerId,
            IOwnerService ownerService,
            IBankTransferService bankTransferService,
            ClaimsPrincipal user
        )
        {
            var isOwnerEmailValid = await user.IsOwnerEmailMatchingAsync(ownerId, ownerService);
            if (!isOwnerEmailValid)
                return Results.Unauthorized();

            var result = await bankTransferService.GetOwnerTransfersAsync(ownerId);

            if (result.IsSuccess)
                return Results.Ok(result.Value.Select(t => t.ToModel()).ToList());

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }

        internal static async Task<IResult> ReviewBankTransfer(
            Guid ownerId,
            Guid bankTransferId,
            IOwnerService ownerService,
            IBankTransferService bankTransferService,
            ClaimsPrincipal user
        )
        {
            var isOwnerEmailValid = await user.IsOwnerEmailMatchingAsync(ownerId, ownerService);
            if (!isOwnerEmailValid)
                return Results.Unauthorized();

            var result = await bankTransferService.MarkAsReviewedAsync(ownerId, bankTransferId);

            if (result.IsSuccess)
                return Results.NoContent();

            if (result.Error == BankTransferErrors.CouldNotFindBankTransferById)
                return Results.NotFound();

            if (result.Error == BankTransferErrors.BankTransferDoesNotBelongToOwner)
                return Results.Forbid();

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }

        internal static async Task<IResult> ReceiveStripeNotification(HttpRequest request, IBankTransferService bankTransferService)
        {
            // The signature covers the exact bytes sent by Stripe: the body must not be parsed before
            using var reader = new StreamReader(request.Body);
            var payload = await reader.ReadToEndAsync();

            var result = await bankTransferService.HandleNotificationAsync(payload, request.Headers["Stripe-Signature"]);

            if (result.IsSuccess)
                return Results.Ok();

            if (result.Error == PaymentAccountErrors.InvalidNotification)
                return Results.BadRequest();

            // Stripe retries on any error status
            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}
