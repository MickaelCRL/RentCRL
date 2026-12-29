using FluentValidation;
using RentCRL.Domain.RentPayments;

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
            RuleFor(c => c.AmountsApplyFrom)
                .Must(period => RentPeriod.TryParse(period, out _))
                .WithMessage("AmountsApplyFrom must use the yyyy-MM format.")
                .When(c => !string.IsNullOrEmpty(c.AmountsApplyFrom));
        }
    }
}
