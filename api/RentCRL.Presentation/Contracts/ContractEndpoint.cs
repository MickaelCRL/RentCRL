using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using RentCRL.Application.Contracts;
using RentCRL.Application.Invitations;
using RentCRL.Application.PaymentAccounts;
using RentCRL.Application.Properties;
using RentCRL.Application.Users;
using RentCRL.Domain.Base;
using RentCRL.Domain.Contracts;
using RentCRL.Domain.RentPayments;
using RentCRL.Presentation.Users;
using System.Security.Claims;

namespace RentCRL.Presentation.Contracts
{
    public static class ContractEndpoint
    {
        public const string ContractsRoute = "/owners/{ownerId:guid}/contracts";
        public const string ContractRoute = "/owners/{ownerId:guid}/contracts/{contractId:guid}";
        public const string ContractInvitationRoute = "/owners/{ownerId:guid}/contracts/{contractId:guid}/invite";
        public const string TenantContractsRoute = "/tenants/{tenantId:guid}/contracts";
        public const string AcceptTermsRoute = "/tenants/{tenantId:guid}/contracts/{contractId:guid}/accept-terms";

        public static void MapContractEndpoint(this IEndpointRouteBuilder app)
        {
            app.MapPost(ContractsRoute, CreateContract)
                .RequireAuthorization()
                .WithName("CreateContract");

            app.MapGet(ContractsRoute, GetContracts)
                .RequireAuthorization()
                .WithName("GetContracts");

            app.MapDelete(ContractRoute, DeleteContract)
                .RequireAuthorization()
                .WithName("DeleteContract");

            app.MapGet(ContractRoute, GetContract)
               .RequireAuthorization()
               .WithName("GetContract");

            app.MapPatch(ContractRoute, PatchContract)
               .RequireAuthorization()
               .WithName("PatchContract");

            app.MapPost(ContractInvitationRoute, InviteTenant)
               .RequireAuthorization()
               .WithName("InviteTenant");

            app.MapGet(TenantContractsRoute, GetTenantContracts)
               .RequireAuthorization()
               .WithName("GetTenantContracts");

            app.MapPost(AcceptTermsRoute, AcceptTerms)
               .RequireAuthorization()
               .WithName("AcceptTerms");
        }

        internal static async Task<IResult> GetTenantContracts(
            Guid tenantId,
            ITenantService tenantService,
            IContractService contractService,
            ClaimsPrincipal user
        )
        {
            var isTenantEmailValid = await user.IsTenantEmailMatchingAsync(tenantId, tenantService);
            if (!isTenantEmailValid)
                return Results.Unauthorized();

            var result = await contractService.GetTenantContractsAsync(tenantId);

            if (result.IsSuccess)
            {
                var contracts = result.Value.Select(c => c.ToModel()).ToList();
                return Results.Ok(contracts);
            }

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }

        internal static async Task<IResult> AcceptTerms(
            Guid tenantId,
            Guid contractId,
            ITenantService tenantService,
            IContractService contractService,
            ClaimsPrincipal user
        )
        {
            var isTenantEmailValid = await user.IsTenantEmailMatchingAsync(tenantId, tenantService);
            if (!isTenantEmailValid)
                return Results.Unauthorized();

            var result = await contractService.AcceptTermsAsync(tenantId, contractId);

            if (result.IsSuccess)
                return Results.NoContent();

            if (result.Error == ContractErrors.CouldNotFoundContractById)
                return Results.NotFound();

            if (result.Error == ContractErrors.ContractDoesNotBelongToTenant)
                return Results.Forbid();

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }

        internal static async Task<IResult> InviteTenant(
            Guid ownerId,
            Guid contractId,
            IOwnerService ownerService,
            IInvitationService invitationService,
            ClaimsPrincipal user
        )
        {
            var isOwnerEmailValid = await user.IsOwnerEmailMatchingAsync(ownerId, ownerService);
            if (!isOwnerEmailValid)
                return Results.Unauthorized();

            var result = await invitationService.SendTenantInvitationAsync(ownerId, contractId);

            if (result.IsSuccess)
                return Results.NoContent();

            if (result.Error == ContractErrors.CouldNotFoundContractById)
                return Results.NotFound();

            if (result.Error == ContractErrors.ContractDoesNotBelongToOwner)
                return Results.Forbid();

            if (result.Error == ContractErrors.TenantAlreadyAssigned)
                return Results.Conflict();

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }

        internal static async Task<IResult> GetContract(
            Guid ownerId,
            Guid contractId,
            IOwnerService ownerService,
            IContractService contractService,
            IDateTimeProvider dateTimeProvider,
            ClaimsPrincipal user
        )
        {
            var isOwnerEmailValid = await user.IsOwnerEmailMatchingAsync(ownerId, ownerService);
            if (!isOwnerEmailValid)
                return Results.Unauthorized();

            var result = await contractService.GetContractByIdAsync(contractId);

            if (result.IsSuccess)
            {
                if (result.Value.OwnerId != ownerId)
                    return Results.Forbid();

                var contract = result.Value.ToModel(dateTimeProvider);
                return Results.Ok(contract);
            }

            if (result.Error == ContractErrors.CouldNotFoundContractById)
                return Results.NotFound();

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }

        internal static async Task<IResult> PatchContract(
            Guid ownerId,
            Guid contractId,
            [FromBody] UpdateContractModel contractModel,
            IOwnerService ownerService,
            IContractService contractService,
            IValidator<UpdateContractModel> validator,
            IDateTimeProvider dateTimeProvider,
            ClaimsPrincipal user
        )
        {
            var isOwnerEmailValid = await user.IsOwnerEmailMatchingAsync(ownerId, ownerService);
            if (!isOwnerEmailValid)
                return Results.Unauthorized();

            var validationResult = validator.Validate(contractModel);
            if (!validationResult.IsValid)
                return Results.ValidationProblem(validationResult.ToDictionary());

            var contractResult = await contractService.GetContractByIdAsync(contractId);
            if (contractResult.IsSuccess)
            {
                if (contractResult.Value.OwnerId != ownerId)
                    return Results.Forbid();
            }
            else
            {
                if (contractResult.Error == ContractErrors.CouldNotFoundContractById)
                    return Results.NotFound();
                return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
            }

            RentPeriod.TryParse(contractModel.AmountsApplyFrom, out var amountsApplyFrom);

            var result = await contractService.UpdateContractAsync(
                contractId,
                contractModel.TenantEmail,
                contractModel.Rent,
                contractModel.Charges,
                contractModel.Deposit,
                contractModel.FamilyAllowanceFundAmount,
                amountsApplyFrom,
                contractModel.EndDate,
                contractModel.Note ?? string.Empty
            );

            if (result.IsSuccess)
            {
                var contract = result.Value.ToModel(dateTimeProvider);
                return Results.Ok(contract);
            }

            if (result.Error == ContractErrors.CouldNotFoundContractById)
                return Results.NotFound();

            if (result.Error == ContractErrors.TenantAlreadyAssigned
                || result.Error == ContractErrors.OwnerCannotBeTenant
                || result.Error == ContractErrors.EndDateBeforeStartDate
                || result.Error == ContractErrors.ContractHasRentPaymentsAfterEndDate)
                return Results.Conflict(new { code = result.Error.Code });

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }

        internal static async Task<IResult> DeleteContract(
            Guid ownerId,
            Guid contractId,
            IOwnerService ownerService,
            IContractService contractService,
            ClaimsPrincipal user
        )
        {
            var isOwnerEmailValid = await user.IsOwnerEmailMatchingAsync(ownerId, ownerService);
            if (!isOwnerEmailValid)
                return Results.Unauthorized();

            var contractResult = await contractService.GetContractByIdAsync(contractId);
            if (contractResult.IsSuccess)
            {
                if (contractResult.Value.OwnerId != ownerId)
                    return Results.Forbid();
            }
            else
            {
                if (contractResult.Error == ContractErrors.CouldNotFoundContractById)
                    return Results.NotFound();
                return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
            }

            var result = await contractService.DeleteContractByIdAsync(contractId);

            if (result.IsSuccess)
                return Results.NoContent();

            if (result.Error == ContractErrors.ContractHasRentPayments
                || result.Error == ContractErrors.ContractHasBankTransfers)
                return Results.Conflict(new { code = result.Error.Code });

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }

        internal static async Task<IResult> GetContracts(
            Guid ownerId,
            IOwnerService ownerService,
            IContractService contractService,
            IDateTimeProvider dateTimeProvider,
            ClaimsPrincipal user
        )
        {
            var isOwnerEmailValid = await user.IsOwnerEmailMatchingAsync(ownerId, ownerService);
            if (!isOwnerEmailValid)
                return Results.Unauthorized();

            var result = await contractService.GetContractsByOwnerIdAsync(ownerId);

            if (result.IsSuccess)
            {
                var contracts = result.Value.Select(c => c.ToModel(dateTimeProvider)).ToList();
                return Results.Ok(contracts);
            }

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }

        internal static async Task<IResult> CreateContract(
            [FromBody] ContractModel contractModel,
            Guid ownerId,
            IContractService contractService,
            IOwnerService ownerService,
            IPropertyService propertyService,
            IPaymentAccountService paymentAccountService,
            IValidator<ContractModel> validator,
            IDateTimeProvider dateTimeProvider,
            ClaimsPrincipal user
        )
        {
            var validationResult = validator.Validate(contractModel);
            if (!validationResult.IsValid)
                return Results.ValidationProblem(validationResult.ToDictionary());

            var isOwnerEmailValid = await user.IsOwnerEmailMatchingAsync(ownerId, ownerService);
            if (!isOwnerEmailValid)
                return Results.Unauthorized();

            var propertyResult = await propertyService.GetPropertyByIdAsync(contractModel.PropertyId);
            if (!propertyResult.IsSuccess || propertyResult.Value.OwnerId != ownerId)
                return Results.Forbid();

            var result = await contractService.CreateContractAsync(
                ownerId,
                contractModel.PropertyId,
                contractModel.TenantEmail,
                contractModel.Rent,
                contractModel.Charges,
                contractModel.Deposit,
                contractModel.FamilyAllowanceFundAmount,
                contractModel.StartDate,
                contractModel.EndDate,
                contractModel.Note ?? string.Empty
            );

            if (result.IsSuccess)
            {
                // The lease is created even if its IBAN cannot be issued now: the payment account page issues the missing ones
                await paymentAccountService.IssueVirtualIbansAsync(ownerId);

                var newContract = result.Value.ToModel(dateTimeProvider);
                return Results.Ok(newContract);
            }

            if (result.Error == ContractErrors.OwnerCannotBeTenant)
                return Results.Conflict(new { code = result.Error.Code });

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}