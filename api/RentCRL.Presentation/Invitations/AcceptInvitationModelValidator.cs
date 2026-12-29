using FluentValidation;
using RentCRL.Domain;

namespace RentCRL.Presentation.Invitations
{
    public class AcceptInvitationModelValidator : AbstractValidator<AcceptInvitationModel>
    {
        public AcceptInvitationModelValidator()
        {
            RuleFor(m => m.HasAcceptedTerms).Equal(true);
            RuleFor(m => m.FirstName).MaximumLength(100);
            RuleFor(m => m.LastName).MaximumLength(100);
            RuleFor(m => m.PhoneNumber)
                .Matches(Regexes.PhoneNumber)
                .When(m => !string.IsNullOrEmpty(m.PhoneNumber));
        }
    }
}
