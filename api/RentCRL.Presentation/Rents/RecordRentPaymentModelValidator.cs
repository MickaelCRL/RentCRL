using FluentValidation;
using RentCRL.Domain.RentPayments;

namespace RentCRL.Presentation.Rents
{
    public class RecordRentPaymentModelValidator : AbstractValidator<RecordRentPaymentModel>
    {
        public RecordRentPaymentModelValidator()
        {
            RuleFor(m => m.Period)
                .Must(period => RentPeriod.TryParse(period, out _))
                .WithMessage("Period must use the yyyy-MM format.");
            RuleFor(m => m.PaidAt).NotEmpty();
            RuleFor(m => m.FamilyAllowanceFundAmount)
                .GreaterThanOrEqualTo(0)
                .When(m => m.FamilyAllowanceFundAmount.HasValue);
        }
    }
}
