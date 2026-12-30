using AutoFixture;
using AutoFixture.NUnit3;
using RentCRL.Domain.Users;
using RentCRL.Tests.Utils;
using Shouldly;

namespace RentCRL.Domain.Tests.Unit.Users
{
    [TestFixture]
    public class UserTests
    {
        private Fixture _fixture;

        [SetUp]
        public void Setup()
        {
            _fixture = new();
        }

        #region Constructor
        [Test, AutoData]
        public void Constructor_ValidArgument_CreateUser
        (
            Guid id,
            string auth0Id,
            string firstName,
            string lastName
        )
        {
            // Arrange
            var email = _fixture.CreateEmail();
            var phoneNumber = _fixture.CreatePhoneNumber();

            // Act
            var user = new User(id, auth0Id, firstName, lastName, email, phoneNumber, []);

            // Assert
            user.ShouldNotBeNull();
            user.Id.ShouldBe(id);
            user.Auth0Id.ShouldBe(auth0Id);
            user.FirstName.ShouldBe(firstName);
            user.LastName.ShouldBe(lastName);
            user.Email.ShouldBe(email);
            user.EntityType.ShouldBe(nameof(User));
            user.PhoneNumber.ShouldBe(phoneNumber);
        }

        [Test, AutoData]
        public void Constructor_EmptyId_ThrowArgumentException
        (
            string auth0Id,
            string firstName,
            string lastName
        )
        {
            var id = Guid.Empty;
            var email = _fixture.CreateEmail();
            var phoneNumber = _fixture.CreatePhoneNumber();

            // Act
            var action = () =>
            {
                var user = new User
                (
                    id,
                    auth0Id,
                    firstName,
                    lastName,
                    email,
                    phoneNumber,
                    []
                );
            };

            // Assert
            action.ShouldThrow<ArgumentException>();
        }

        [Test, AutoData]
        public void Constructor_NullOrEmptyAuth0Id_ThrowArgumentException
        (
            Guid id,
            string firstName,
            string lastName
        )
        {
            var email = _fixture.CreateEmail();
            var phoneNumber = _fixture.CreatePhoneNumber();
            var auth0Id = string.Empty;

            // Act 
            var action = () =>
            {
                var user = new User
                (
                    id,
                    auth0Id,
                    firstName,
                    lastName,
                    email,
                    phoneNumber,
                    []
                );
            };

            // Assert
            action.ShouldThrow<ArgumentException>();
        }

        [Test, AutoData]
        public void Constructor_NullOrEmptyFirstName_ThrowArgumentException
        (
            Guid id,
            string auth0Id,
            string lastName
        )
        {
            var email = _fixture.CreateEmail();
            var phoneNumber = _fixture.CreatePhoneNumber();
            var firstName = string.Empty;

            // Act
            var action = () =>
            {
                var user = new User
               (
                   id,
                   auth0Id,
                   firstName,
                   lastName,
                   email,
                   phoneNumber,
                   []
               );
            };

            // Assert
            action.ShouldThrow<ArgumentException>();
        }

        [Test, AutoData]
        public void Constructor_NullOrEmptyLastName_ThrowArgumentException
         (
            Guid id,
            string auth0Id,
            string firstName
        )
        {
            var email = _fixture.CreateEmail();
            var phoneNumber = _fixture.CreatePhoneNumber();
            var lastName = string.Empty;

            // Act
            var action = () =>
            {
                var user = new User
               (
                   id,
                   auth0Id,
                   firstName,
                   lastName,
                   email,
                   phoneNumber,
                   []
               );
            };

            // Assert
            action.ShouldThrow<ArgumentException>();
        }

        [TestCase("")]
        [TestCase("invalidEmail")]
        [TestCase("@invaildEmail.com")]
        public void Constructor_InvalidEmail_ThrowArgumentException
        (
            string email
        )
        {
            var id = Guid.NewGuid();
            var auth0Id = _fixture.Create<string>();
            var firstName = _fixture.Create<string>();
            var lastName = _fixture.Create<string>();
            var phoneNumber = _fixture.CreatePhoneNumber();

            // Act
            var action = () =>
            {
                var user = new User
               (
                   id,
                   auth0Id,
                   firstName,
                   lastName,
                   email,
                   phoneNumber,
                   []
               );
            };

            // Assert
            action.ShouldThrow<ArgumentException>();
        }

        [TestCase("+toto")]
        [TestCase("skululu")]
        public void Constructor_InvalidPhoneNumber_ThrowArgumentException
        (
            string phoneNumber
        )
        {
            var id = Guid.NewGuid();
            var auth0Id = _fixture.Create<string>();
            var firstName = _fixture.Create<string>();
            var lastName = _fixture.Create<string>();
            var email = _fixture.CreateEmail();

            // Act
            var action = () =>
            {
                var user = new User
                 (
                     id,
                     auth0Id,
                     firstName,
                     lastName,
                     email,
                     phoneNumber,
                     []
                 );
            };

            // Assert
            action.ShouldThrow<ArgumentException>();
        }

        // Role and profile always go together
        [TestCase(Role.Owner, false)]
        [TestCase(Role.Tenant, true)]
        public void Constructor_OwnerRoleAndProfileDoNotMatch_ThrowArgumentException(Role role, bool hasOwnerProfile)
        {
            var ownerProfile = hasOwnerProfile ? new OwnerProfile(_fixture.CreateAddress()) : null;

            var action = () => new User(Guid.NewGuid(), "auth0", "Jeanne", "Martin", _fixture.CreateEmail(), _fixture.CreatePhoneNumber(), [role], ownerProfile);

            action.ShouldThrow<ArgumentException>();
        }

        [Test]
        public void Constructor_OwnerAndTenant_HaveBothRoles()
        {
            var user = OwnerBuilder.Build().WithTenantRole().Create();

            user.IsOwner.ShouldBeTrue();
            user.IsTenant.ShouldBeTrue();
        }
        #endregion
    }
}
