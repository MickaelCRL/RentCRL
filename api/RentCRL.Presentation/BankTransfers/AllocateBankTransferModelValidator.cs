using FluentValidation;
using RentCRL.Domain.RentPayments;

namespace RentCRL.Presentation.BankTransfers
{
    public class AllocateBankTransferModelValidator : AbstractValidator<AllocateBankTransferModel>
    {
        public AllocateBankTransferModelValidator()
        {
            RuleFor(m => m.Rents).NotEmpty();
            RuleForEach(m => m.Rents)
                .Must(rent => RentPeriod.TryParse(rent.Period, out _))
                .WithMessage("Period must use the yyyy-MM format.");
        }
    }
}
