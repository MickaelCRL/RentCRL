using FluentValidation;
using RentCRL.Domain;

namespace RentCRL.Presentation.Users
{
    public class UpdateTenantModelValidator : AbstractValidator<UpdateTenantModel>
    {
        public UpdateTenantModelValidator()
        {
            RuleFor(t => t.FirstName).NotEmpty();
            RuleFor(t => t.LastName).NotEmpty();
            RuleFor(t => t.PhoneNumber).NotEmpty().Matches(Regexes.PhoneNumber);
        }
    }
}
