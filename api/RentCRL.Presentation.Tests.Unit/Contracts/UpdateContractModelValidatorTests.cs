using FluentValidation.TestHelper;
using RentCRL.Presentation.Contracts;

namespace RentCRL.Presentation.Tests.Unit.Contracts
{
    public class UpdateContractModelValidatorTests
    {
        private UpdateContractModelValidator _validator;
        private UpdateContractModel _model;

        [SetUp]
        public void Setup()
        {
            _validator = new UpdateContractModelValidator();
            _model = new UpdateContractModel("tenant@example.com", 800m, 50m, 800m, 0m, null, null);
        }

        [Test]
        public void Validate_ModelIsValid_NoError()
        {
            var result = _validator.TestValidate(_model);

            result.ShouldNotHaveAnyValidationErrors();
        }

        [TestCase("")]
        [TestCase("not-an-email")]
        public void Validate_InvalidTenantEmail_HasError(string tenantEmail)
        {
            var result = _validator.TestValidate(_model with { TenantEmail = tenantEmail });

            result.ShouldHaveValidationErrorFor(m => m.TenantEmail);
        }

        [Test]
        public void Validate_InvalidAmountsApplyFrom_HasError()
        {
            var result = _validator.TestValidate(_model with { AmountsApplyFrom = "05/2026" });

            result.ShouldHaveValidationErrorFor(m => m.AmountsApplyFrom);
        }

        [Test]
        public void Validate_RentIsZero_HasError()
        {
            var result = _validator.TestValidate(_model with { Rent = 0 });

            result.ShouldHaveValidationErrorFor(m => m.Rent);
        }

        [Test]
        public void Validate_NegativeAmounts_HasErrors()
        {
            var result = _validator.TestValidate(_model with { Charges = -1, Deposit = -1, FamilyAllowanceFundAmount = -1 });

            result.ShouldHaveValidationErrorFor(m => m.Charges);
            result.ShouldHaveValidationErrorFor(m => m.Deposit);
            result.ShouldHaveValidationErrorFor(m => m.FamilyAllowanceFundAmount);
        }
    }
}
