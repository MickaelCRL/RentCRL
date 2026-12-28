using FluentValidation.TestHelper;
using RentCRL.Presentation.Users;

namespace RentCRL.Presentation.Tests.Unit.Users
{
    public class UpdateTenantModelValidatorTests
    {
        private UpdateTenantModelValidator _validator;
        private UpdateTenantModel _model;

        [SetUp]
        public void Setup()
        {
            _validator = new UpdateTenantModelValidator();
            _model = new UpdateTenantModel("Paul", "Durand", "+33612345678");
        }

        [Test]
        public void Validate_ModelIsValid_NoError()
        {
            var result = _validator.TestValidate(_model);

            result.ShouldNotHaveAnyValidationErrors();
        }

        [Test]
        public void Validate_InvalidFields_HasErrors()
        {
            var result = _validator.TestValidate(new UpdateTenantModel(string.Empty, string.Empty, "12"));

            result.ShouldHaveValidationErrorFor(m => m.FirstName);
            result.ShouldHaveValidationErrorFor(m => m.LastName);
            result.ShouldHaveValidationErrorFor(m => m.PhoneNumber);
        }
    }
}
