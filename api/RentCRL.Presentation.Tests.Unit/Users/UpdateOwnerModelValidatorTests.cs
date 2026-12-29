using FluentValidation.TestHelper;
using RentCRL.Presentation.Addresses;
using RentCRL.Presentation.Users;

namespace RentCRL.Presentation.Tests.Unit.Users
{
    public class UpdateOwnerModelValidatorTests
    {
        private UpdateOwnerModelValidator _validator;
        private UpdateOwnerModel _model;

        [SetUp]
        public void Setup()
        {
            _validator = new UpdateOwnerModelValidator();
            _model = new UpdateOwnerModel("Jeanne", "Martin", "+33612345678", new AddressModel("12 rue", null, "75000", "Paris", "France"));
        }

        [Test]
        public void Validate_ModelIsValid_NoError()
        {
            var result = _validator.TestValidate(_model);

            result.ShouldNotHaveAnyValidationErrors();
        }

        [Test]
        public void Validate_EmptyNames_HasErrors()
        {
            var result = _validator.TestValidate(_model with { FirstName = string.Empty, LastName = string.Empty });

            result.ShouldHaveValidationErrorFor(m => m.FirstName);
            result.ShouldHaveValidationErrorFor(m => m.LastName);
        }

        [Test]
        public void Validate_InvalidPhoneNumber_HasError()
        {
            var result = _validator.TestValidate(_model with { PhoneNumber = "12" });

            result.ShouldHaveValidationErrorFor(m => m.PhoneNumber);
        }

        [Test]
        public void Validate_AddressIsNull_HasError()
        {
            var result = _validator.TestValidate(_model with { Address = null });

            result.ShouldHaveValidationErrorFor(m => m.Address);
        }

        [Test]
        public void Validate_CompanyWithSiren_NoError()
        {
            var result = _validator.TestValidate(_model with { CompanyName = "SCI Les Lilas", Siren = "123456789", TradeRegisterCity = "Lyon" });

            result.ShouldNotHaveAnyValidationErrors();
        }

        [TestCase("")]
        [TestCase("12345")]
        public void Validate_CompanyWithInvalidSiren_HasError(string siren)
        {
            var result = _validator.TestValidate(_model with { CompanyName = "SCI Les Lilas", Siren = siren });

            result.ShouldHaveValidationErrorFor(m => m.Siren);
        }

        [Test]
        public void Validate_CompanyWithoutTradeRegisterCity_HasError()
        {
            var result = _validator.TestValidate(_model with { CompanyName = "SCI Les Lilas", Siren = "123456789" });

            result.ShouldHaveValidationErrorFor(o => o.TradeRegisterCity);
        }

        [Test]
        public void Validate_SirenWithoutCompanyName_HasError()
        {
            var result = _validator.TestValidate(_model with { Siren = "123456789" });

            result.ShouldHaveValidationErrorFor(m => m.CompanyName);
        }
    }
}
