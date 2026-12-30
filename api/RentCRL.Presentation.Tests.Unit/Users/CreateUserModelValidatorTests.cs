using FluentValidation.TestHelper;
using RentCRL.Presentation.Users;

namespace RentCRL.Presentation.Tests.Unit.Users
{
    public class CreateUserModelValidatorTests
    {
        private readonly CreateUserModelValidator _validator = new();
        private readonly CreateUserModel _model = new("Jeanne", "Martin", "+33612345678");

        [Test]
        public void Validate_ModelIsValid_NoError()
        {
            _validator.TestValidate(_model).ShouldNotHaveAnyValidationErrors();
        }

        [Test]
        public void Validate_FieldsAreEmpty_Error()
        {
            var result = _validator.TestValidate(new CreateUserModel("", "", ""));

            result.ShouldHaveValidationErrorFor(u => u.FirstName);
            result.ShouldHaveValidationErrorFor(u => u.LastName);
            result.ShouldHaveValidationErrorFor(u => u.PhoneNumber);
        }

        [Test]
        public void Validate_InvalidPhoneNumber_Error()
        {
            _validator.TestValidate(_model with { PhoneNumber = "abc" }).ShouldHaveValidationErrorFor(u => u.PhoneNumber);
        }
    }
}
