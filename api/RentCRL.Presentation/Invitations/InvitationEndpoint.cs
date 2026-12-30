using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using RentCRL.Application.Invitations;
using RentCRL.Domain.Contracts;
using RentCRL.Domain.Users;
using RentCRL.Presentation.Users;
using System.Security.Claims;

namespace RentCRL.Presentation.Invitations
{
    public static class InvitationEndpoint
    {
        public const string PendingInvitationsRoute = "/invitations";
        public const string InvitationRoute = "/invitations/{contractId:guid}";
        public const string AcceptInvitationRoute = "/invitations/{contractId:guid}/accept";

        public static void MapInvitationEndpoint(this IEndpointRouteBuilder app)
        {
            app.MapGet(PendingInvitationsRoute, GetPendingInvitations)
                .RequireAuthorization()
                .WithName("GetPendingInvitations");

            app.MapGet(InvitationRoute, GetInvitation)
                .RequireAuthorization()
                .WithName("GetInvitation");

            app.MapPost(AcceptInvitationRoute, AcceptInvitation)
                .RequireAuthorization()
                .WithName("AcceptInvitation");
        }

        internal static async Task<IResult> GetPendingInvitations(IInvitationService invitationService, ClaimsPrincipal user)
        {
            var email = user.GetEmail();
            if (string.IsNullOrEmpty(email))
                return Results.Unauthorized();

            // The invitation link proves that the email belongs to the user. Without it, only a verified email does.
            if (!user.IsEmailVerified())
                return Results.Ok(new List<InvitationModel>());

            var result = await invitationService.GetPendingInvitationsAsync(email);

            if (result.IsSuccess)
                return Results.Ok(result.Value.Select(i => i.ToModel()).ToList());

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }

        internal static async Task<IResult> GetInvitation(
            Guid contractId,
            IInvitationService invitationService,
            ClaimsPrincipal user
        )
        {
            var email = user.GetEmail();
            if (string.IsNullOrEmpty(email))
                return Results.Unauthorized();

            var result = await invitationService.GetTenantInvitationAsync(contractId, email);

            if (result.IsSuccess)
                return Results.Ok(result.Value.ToModel());

            if (result.Error == ContractErrors.CouldNotFoundContractById)
                return Results.NotFound();

            if (result.Error == ContractErrors.InvitationEmailMismatch)
                return Results.Forbid();

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }

        internal static async Task<IResult> AcceptInvitation(
            Guid contractId,
            [FromBody] AcceptInvitationModel acceptInvitationModel,
            IInvitationService invitationService,
            IValidator<AcceptInvitationModel> validator,
            ClaimsPrincipal user
        )
        {
            var validationResult = validator.Validate(acceptInvitationModel);
            if (!validationResult.IsValid)
                return Results.ValidationProblem(validationResult.ToDictionary());

            var email = user.GetEmail();
            var auth0Id = user.GetAuth0Id();
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(auth0Id))
                return Results.Unauthorized();

            var result = await invitationService.AcceptTenantInvitationAsync(
                contractId,
                auth0Id,
                email,
                acceptInvitationModel.FirstName,
                acceptInvitationModel.LastName,
                acceptInvitationModel.PhoneNumber
            );

            if (result.IsSuccess)
                return Results.Ok(result.Value.ToModel());

            if (result.Error == ContractErrors.CouldNotFoundContractById)
                return Results.NotFound();

            if (result.Error == ContractErrors.InvitationEmailMismatch)
                return Results.Forbid();

            // The code lets the frontend display the right message for each conflict
            if (result.Error == ContractErrors.TenantAlreadyAssigned || result.Error == ContractErrors.OwnerCannotBeTenant)
                return Results.Conflict(new { code = result.Error.Code });

            if (result.Error == UserErrors.TenantProfileRequired)
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    { nameof(AcceptInvitationModel), [result.Error.Message] }
                });

            return Results.Problem(statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}
