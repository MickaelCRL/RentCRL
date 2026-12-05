using AutoFixture;
using FluentValidation.TestHelper;
using RentCRL.Presentation.Invitations;
using RentCRL.Tests.Utils;

namespace RentCRL.Presentation.Tests.Unit.Invitations
{
    public class AcceptInvitationModelValidatorTests
    {
        private Fixture _fixture;
        private AcceptInvitationModelValidator _validator;
        private AcceptInvitationModel _model;

        [SetUp]
        public void Setup()
        {
            _fixture = new Fixture();
            _validator = new AcceptInvitationModelValidator();
            _model = new AcceptInvitationModel("Jean", "Dupont", _fixture.CreatePhoneNumber());
        }

        [Test]
        public void Validate_ModelIsValid_NoError()
        {
            var result = _validator.TestValidate(_model);
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Test]
        public void Validate_ProfileIsEmpty_NoError()
        {
            var result = _validator.TestValidate(new AcceptInvitationModel(null, null, null));
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Test]
        public void Validate_PhoneNumberIsInvalid_Error()
        {
            var model = _model with { PhoneNumber = "abc" };
            var result = _validator.TestValidate(model);
            result.ShouldHaveValidationErrorFor(m => m.PhoneNumber);
        }
    }
}
