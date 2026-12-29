using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using RentCRL.Application.Rents;
using RentCRL.Application.Users;
using RentCRL.Domain.Contracts;
using RentCRL.Domain.Emails;
using RentCRL.Domain.RentPayments;
using RentCRL.Domain.Results;
using RentCRL.Presentation.Users;
using System.Security.Claims;

namespace RentCRL.Presentation.Rents
{
    public static class RentEndpoint
    {
        public const string OwnerRentsRoute = "/owners/{ownerId:guid}/rents";
        public const string OwnerUnpaidRentsRoute = "/owners/{ownerId:guid}/rents/unpaid";
        public const string ContractRentPaymentsRoute = "/owners/{ownerId:guid}/contracts/{contractId:guid}/rent-payments";
        public const string OwnerRentPaymentRoute = "/owners/{ownerId:guid}/rent-payments/{rentPaymentId:guid}";
        public const string OwnerReceiptRoute = "/owners/{ownerId:guid}/rent-payments/{rentPaymentId:guid}/receipt";
        public const string SendReceiptRoute = "/owners/{ownerId:guid}/rent-payments/{rentPaymentId:guid}/receipt/send";
        public const string TenantRentPaymentsRoute = "/tenants/{tenantId:guid}/rent-payments";
        public const string TenantReceiptRoute = "/tenants/{tenantId:guid}/rent-payments/{rentPaymentId:guid}/receipt";

        private const string PdfContentType = "application/pdf";

        public static void MapRentEndpoint(this IEndpointRouteBuilder app)
        {
            app.MapGet(OwnerRentsRoute, GetOwnerRents)
                .RequireAuthorization()
                .WithName("GetOwnerRents");

            app.MapGet(OwnerUnpaidRentsRoute, GetOwnerUnpaidRents)
                .RequireAuthorization()
                .WithName("GetOwnerUnpaidRents");

            app.MapPost(ContractRentPaymentsRoute, RecordRentPayment)
                .RequireAuthorization()
                .WithName("RecordRentPayment");

            app.MapDelete(OwnerRentPaymentRoute, DeleteRentPayment)
                .RequireAuthorization()
                .WithName("DeleteRentPayment");

            app.MapGet(OwnerReceiptRoute, GetOwnerReceipt)
                .RequireAuthorization()
                .WithName("GetOwnerReceipt");

            app.MapPost(SendReceiptRoute, SendReceipt)
                .RequireAuthorization()
                .WithName("SendReceipt");

            app.MapGet(TenantRentPaymentsRoute, GetTenantRentPayments)
                .RequireAuthorization()
                .WithName("GetTenantRentPayments");

            app.MapGet(TenantReceiptRoute, GetTenantReceipt)
                .RequireAuthorization()
                .WithName("GetTenantReceipt");
        }

        internal static async Task<IResult> GetOwnerRents(
            Guid ownerId,
            [FromQuery] string period,
            IOwnerService ownerService,
            IRentService rentService,
            ClaimsPrincipal user
        )
        {
            if (!RentPeriod.TryParse(period, out var rentPeriod))
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    { nameof(period), ["Period must use the yyyy-MM format."] }
                });

            var isOwnerEmailValid = await user.IsOwnerEmailMatchingAsync(ownerId, ownerService);
            if (!isOwnerEmailValid)
                return Results.Unauthorized();

            var result = await rentService.GetOwnerRentsAsync(ownerId, rentPeriod);

            if (result.IsSuccess)
                return Results.Ok(result.Value.Select(line => line.ToModel()).ToList());

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }

        internal static async Task<IResult> GetOwnerUnpaidRents(
            Guid ownerId,
            IOwnerService ownerService,
            IRentService rentService,
            ClaimsPrincipal user
        )
        {
            var isOwnerEmailValid = await user.IsOwnerEmailMatchingAsync(ownerId, ownerService);
            if (!isOwnerEmailValid)
                return Results.Unauthorized();

            var result = await rentService.GetOwnerUnpaidRentsAsync(ownerId);

            if (result.IsSuccess)
                return Results.Ok(result.Value.Select(line => line.ToModel()).ToList());

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }

        internal static async Task<IResult> RecordRentPayment(
            Guid ownerId,
            Guid contractId,
            [FromBody] RecordRentPaymentModel model,
            IOwnerService ownerService,
            IRentService rentService,
            IValidator<RecordRentPaymentModel> validator,
            ClaimsPrincipal user
        )
        {
            var validationResult = validator.Validate(model);
            if (!validationResult.IsValid)
                return Results.ValidationProblem(validationResult.ToDictionary());

            var isOwnerEmailValid = await user.IsOwnerEmailMatchingAsync(ownerId, ownerService);
            if (!isOwnerEmailValid)
                return Results.Unauthorized();

            RentPeriod.TryParse(model.Period, out var period);

            var result = await rentService.RecordRentPaymentAsync(ownerId, contractId, period, model.PaidAt, model.FamilyAllowanceFundAmount);

            if (result.IsSuccess)
                return Results.Ok(result.Value.ToModel());

            if (result.Error == ContractErrors.CouldNotFoundContractById)
                return Results.NotFound();

            if (result.Error == ContractErrors.ContractDoesNotBelongToOwner)
                return Results.Forbid();

            // The code lets the frontend display the right message
            if (result.Error == RentPaymentErrors.RentAlreadyPaid
                || result.Error == RentPaymentErrors.ContractHasNoTenant
                || result.Error == RentPaymentErrors.ContractNotActiveForPeriod)
                return Results.Conflict(new { code = result.Error.Code });

            if (result.Error == RentPaymentErrors.PaidAtInFuture)
                return ValidationError(nameof(RecordRentPaymentModel.PaidAt), result.Error);

            if (result.Error == RentPaymentErrors.InvalidFamilyAllowanceFundAmount)
                return ValidationError(nameof(RecordRentPaymentModel.FamilyAllowanceFundAmount), result.Error);

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }

        internal static async Task<IResult> DeleteRentPayment(
            Guid ownerId,
            Guid rentPaymentId,
            IOwnerService ownerService,
            IRentService rentService,
            ClaimsPrincipal user
        )
        {
            var isOwnerEmailValid = await user.IsOwnerEmailMatchingAsync(ownerId, ownerService);
            if (!isOwnerEmailValid)
                return Results.Unauthorized();

            var result = await rentService.DeleteRentPaymentAsync(ownerId, rentPaymentId);

            if (result.IsSuccess)
                return Results.NoContent();

            return MapRentPaymentError(result.Error);
        }

        internal static async Task<IResult> GetOwnerReceipt(
            Guid ownerId,
            Guid rentPaymentId,
            IOwnerService ownerService,
            IReceiptService receiptService,
            ClaimsPrincipal user
        )
        {
            var isOwnerEmailValid = await user.IsOwnerEmailMatchingAsync(ownerId, ownerService);
            if (!isOwnerEmailValid)
                return Results.Unauthorized();

            var result = await receiptService.GetOwnerReceiptAsync(ownerId, rentPaymentId);

            if (result.IsSuccess)
                return Results.File(result.Value.Content, PdfContentType, result.Value.FileName);

            return MapRentPaymentError(result.Error);
        }

        internal static async Task<IResult> SendReceipt(
            Guid ownerId,
            Guid rentPaymentId,
            IOwnerService ownerService,
            IReceiptService receiptService,
            ClaimsPrincipal user
        )
        {
            var isOwnerEmailValid = await user.IsOwnerEmailMatchingAsync(ownerId, ownerService);
            if (!isOwnerEmailValid)
                return Results.Unauthorized();

            var result = await receiptService.SendReceiptAsync(ownerId, rentPaymentId);

            if (result.IsSuccess)
                return Results.NoContent();

            if (result.Error == EmailErrors.CouldNotSendEmail)
                return Results.Problem(statusCode: StatusCodes.Status502BadGateway);

            return MapRentPaymentError(result.Error);
        }

        internal static async Task<IResult> GetTenantRentPayments(
            Guid tenantId,
            ITenantService tenantService,
            IRentService rentService,
            ClaimsPrincipal user
        )
        {
            var isTenantEmailValid = await user.IsTenantEmailMatchingAsync(tenantId, tenantService);
            if (!isTenantEmailValid)
                return Results.Unauthorized();

            var result = await rentService.GetTenantRentPaymentsAsync(tenantId);

            if (result.IsSuccess)
                return Results.Ok(result.Value.Select(payment => payment.ToModel()).ToList());

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }

        internal static async Task<IResult> GetTenantReceipt(
            Guid tenantId,
            Guid rentPaymentId,
            ITenantService tenantService,
            IReceiptService receiptService,
            ClaimsPrincipal user
        )
        {
            var isTenantEmailValid = await user.IsTenantEmailMatchingAsync(tenantId, tenantService);
            if (!isTenantEmailValid)
                return Results.Unauthorized();

            var result = await receiptService.GetTenantReceiptAsync(tenantId, rentPaymentId);

            if (result.IsSuccess)
                return Results.File(result.Value.Content, PdfContentType, result.Value.FileName);

            return MapRentPaymentError(result.Error);
        }

        private static IResult MapRentPaymentError(Error error)
        {
            if (error == RentPaymentErrors.CouldNotFoundRentPaymentById)
                return Results.NotFound();

            if (error == RentPaymentErrors.RentPaymentDoesNotBelongToUser)
                return Results.Forbid();

            if (error == RentPaymentErrors.ReceiptAlreadyDelivered
                || error == RentPaymentErrors.RentPaidByBankTransfer
                || error == RentPaymentErrors.ElectronicReceiptNotAccepted)
                return Results.Conflict(new { code = error.Code });

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }

        private static IResult ValidationError(string field, Error error)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                { field, [error.Message] }
            });
        }
    }
}
