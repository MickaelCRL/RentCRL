using FluentValidation.TestHelper;
using RentCRL.Presentation.BankTransfers;

namespace RentCRL.Presentation.Tests.Unit.BankTransfers
{
    public class AllocateBankTransferModelValidatorTests
    {
        private readonly AllocateBankTransferModelValidator _validator = new();

        [TestCase("2026-02", true)]
        [TestCase("02/2026", false)]
        public void Validate_CheckPeriodFormat(string period, bool isValid)
        {
            var result = _validator.TestValidate(new AllocateBankTransferModel([new SelectedRentModel(Guid.NewGuid(), period)]));

            Assert.That(result.IsValid, Is.EqualTo(isValid));
        }

        [Test]
        public void Validate_NoRent_HasError()
        {
            var result = _validator.TestValidate(new AllocateBankTransferModel([]));

            result.ShouldHaveValidationErrorFor(m => m.Rents);
        }
    }
}
