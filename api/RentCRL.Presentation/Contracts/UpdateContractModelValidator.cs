using FluentValidation;

namespace RentCRL.Presentation.Contracts
{
    public class UpdateContractModelValidator : AbstractValidator<UpdateContractModel>
    {
        public UpdateContractModelValidator()
        {
            RuleFor(c => c.TenantEmail).NotEmpty().EmailAddress();
            RuleFor(c => c.Rent).GreaterThan(0);
            RuleFor(c => c.Charges).GreaterThanOrEqualTo(0);
            RuleFor(c => c.Deposit).GreaterThanOrEqualTo(0);
            RuleFor(c => c.FamilyAllowanceFundAmount).GreaterThanOrEqualTo(0);
        }
    }
}
