using FluentValidation.TestHelper;
using RentCRL.Presentation.Rents;

namespace RentCRL.Presentation.Tests.Unit.Rents
{
    public class RecordRentPaymentModelValidatorTests
    {
        private RecordRentPaymentModelValidator _validator;
        private RecordRentPaymentModel _model;

        [SetUp]
        public void Setup()
        {
            _validator = new RecordRentPaymentModelValidator();
            _model = new RecordRentPaymentModel("2026-03", DateTimeOffset.UtcNow, 150m);
        }

        [Test]
        public void Validate_ModelIsValid_NoError()
        {
            var result = _validator.TestValidate(_model);

            result.ShouldNotHaveAnyValidationErrors();
        }

        [Test]
        public void Validate_HousingAidNotProvided_NoError()
        {
            var result = _validator.TestValidate(_model with { FamilyAllowanceFundAmount = null });

            result.ShouldNotHaveAnyValidationErrors();
        }

        [TestCase("")]
        [TestCase("2026-3")]
        [TestCase("mars 2026")]
        public void Validate_InvalidPeriod_HasError(string period)
        {
            var result = _validator.TestValidate(_model with { Period = period });

            result.ShouldHaveValidationErrorFor(m => m.Period);
        }

        [Test]
        public void Validate_EmptyPaidAt_HasError()
        {
            var result = _validator.TestValidate(_model with { PaidAt = default });

            result.ShouldHaveValidationErrorFor(m => m.PaidAt);
        }

        [Test]
        public void Validate_NegativeHousingAid_HasError()
        {
            var result = _validator.TestValidate(_model with { FamilyAllowanceFundAmount = -1 });

            result.ShouldHaveValidationErrorFor(m => m.FamilyAllowanceFundAmount);
        }
    }
}
