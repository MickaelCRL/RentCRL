using AutoFixture;
using FluentValidation.TestHelper;
using RentCRL.Presentation.Addresses;
using RentCRL.Presentation.Users;
using RentCRL.Tests.Utils;

namespace RentCRL.Presentation.Tests.Unit.Users
{
    public class OwnerModelValidatorTests
    {
        private Fixture _fixture;
        private OwnerModelValidator _validator;
        private OwnerModel _ownerModel;

        [SetUp]
        public void Setup()
        {
            _fixture = new();
            _validator = new();

            _ownerModel = new
            (
                _fixture.Create<Guid>(),
                _fixture.Create<string>(),
                _fixture.Create<string>(),
                _fixture.Create<string>(),
                _fixture.CreateEmail(),
                _fixture.CreatePhoneNumber(),
                _fixture.CreateAddress().ToModel()
            );
        }

        [Test]
        public void Validate_ModelIsValid_NoError()
        {
            var ownerModel = _ownerModel;
            var result = _validator.TestValidate(ownerModel);
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Test]
        public void Validate_FirstNameIsEmpty_Error()
        {
            var ownerModel = _ownerModel with { FirstName = string.Empty };
            var result = _validator.TestValidate(ownerModel);
            result.ShouldHaveValidationErrorFor(o => o.FirstName);
        }

        [Test]
        public void Validate_LastNameIsEmpty_Error()
        {
            var ownerModel = _ownerModel with { LastName = string.Empty };
            var result = _validator.TestValidate(ownerModel);
            result.ShouldHaveValidationErrorFor(o => o.LastName);
        }

        [Test]
        public void Validate_EmailNotMatchRegex_Error()
        {
            var ownerModel = _ownerModel with { Email = string.Empty };
            var result = _validator.TestValidate(ownerModel);
            result.ShouldHaveValidationErrorFor(o => o.Email);
        }

        [Test]
        public void Validate_PhoneNumberNotMatchRegex_Error()
        {
            var ownerModel = _ownerModel with { PhoneNumber = string.Empty };
            var result = _validator.TestValidate(ownerModel);
            result.ShouldHaveValidationErrorFor(o => o.PhoneNumber);
        }

        [Test]
        public void Validate_AddressIsNull_Error()
        {
            var ownerModel = _ownerModel with { Address = null };
            var result = _validator.TestValidate(ownerModel);
            result.ShouldHaveValidationErrorFor(o => o.Address);
        }

        [Test]
        public void Validate_CompanyWithSiren_NoError()
        {
            var result = _validator.TestValidate(_ownerModel with { CompanyName = "SCI Les Lilas", Siren = "123456789", TradeRegisterCity = "Lyon" });

            result.ShouldNotHaveAnyValidationErrors();
        }

        [TestCase("")]
        [TestCase("12345")]
        public void Validate_CompanyWithInvalidSiren_HasError(string siren)
        {
            var result = _validator.TestValidate(_ownerModel with { CompanyName = "SCI Les Lilas", Siren = siren });

            result.ShouldHaveValidationErrorFor(o => o.Siren);
        }

        [Test]
        public void Validate_CompanyWithoutTradeRegisterCity_HasError()
        {
            var result = _validator.TestValidate(_ownerModel with { CompanyName = "SCI Les Lilas", Siren = "123456789" });

            result.ShouldHaveValidationErrorFor(o => o.TradeRegisterCity);
        }

        [Test]
        public void Validate_SirenWithoutCompanyName_HasError()
        {
            var result = _validator.TestValidate(_ownerModel with { Siren = "123456789" });

            result.ShouldHaveValidationErrorFor(o => o.CompanyName);
        }
    }
}
