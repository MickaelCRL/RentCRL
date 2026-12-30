using AutoFixture;
using AutoFixture.NUnit3;
using Moq;
using RentCRL.Application.Users;
using RentCRL.Domain;
using RentCRL.Domain.Base;
using RentCRL.Domain.Users;
using RentCRL.Tests.Utils;
using Shouldly;

namespace RentCRL.Application.Tests.Unit.Users
{
    public class OwnerServiceTests
    {
        private Mock<IGuidProvider> _guidProviderMock;
        private Mock<IUserRepository> _userRepositoryMock;
        private OwnerService _ownerService;
        private Fixture _fixture;

        [SetUp]
        public void Setup()
        {
            _guidProviderMock = new Mock<IGuidProvider>();
            _userRepositoryMock = new Mock<IUserRepository>();
            _ownerService = new OwnerService(_guidProviderMock.Object, _userRepositoryMock.Object);
            _fixture = new Fixture();
        }

        [Test, AutoData]
        public async Task CreateOwnerAsync_OwnerNotExist_CreateOwner(Guid ownerId, string auth0Id, string firstName, string lastName)
        {
            var email = _fixture.CreateEmail();
            var phoneNumber = _fixture.CreatePhoneNumber();
            var address = new Address("12 rue", null, "75000", "Paris", "France");
            _guidProviderMock
                .Setup(p => p.NewGuid())
                .Returns(ownerId);

            User ownerCreated = null;

            _userRepositoryMock
                .Setup(r => r.AddAsync(It.IsAny<User>()))
                .Callback((User owner) => { ownerCreated = owner; })
                .ReturnsAsync((User owner) => owner);

            await _ownerService.CreateOwnerAsync(auth0Id, firstName, lastName, email, phoneNumber, address, new Company("SCI Les Lilas", "123456789", "Lyon"));

            ownerCreated.ShouldNotBeNull();
            ownerCreated.Roles.ShouldBe([Role.Owner]);
            ownerCreated.OwnerProfile.Company.ShouldBe(new Company("SCI Les Lilas", "123456789", "Lyon"));
            ownerCreated.Auth0Id.ShouldBe(auth0Id);
            ownerCreated.FirstName.ShouldBe(firstName);
            ownerCreated.LastName.ShouldBe(lastName);
            ownerCreated.Email.ShouldBe(email);
            ownerCreated.PhoneNumber.ShouldBe(phoneNumber);
            ownerCreated.OwnerProfile.Address.ShouldBe(address);
        }

        [Test, AutoData]
        public async Task CreateOwnerAsync_OwnerExists_ReturnFailure(Guid ownerId, string auth0Id, string firstName, string lastName)
        {
            var email = _fixture.CreateEmail();
            var phoneNumber = _fixture.CreatePhoneNumber();
            var address = new Address("12 rue", null, "75000", "Paris", "France");
            _guidProviderMock 
                .Setup(p => p.NewGuid())
                .Returns(ownerId);

            var owner = OwnerBuilder
                .Build()
                .WithEmail(email)
                .WithAddress(address)
                .Create();

            _userRepositoryMock
                .Setup(r => r.GetByEmailAsync(email))
                .ReturnsAsync(owner);

            var response = await _ownerService.CreateOwnerAsync(auth0Id, firstName, lastName, email, phoneNumber, address, null);

            response.IsSuccess.ShouldBeFalse();
            response.Error.ShouldBe(UserErrors.OwnerProfileAlreadyExists);
        }

        [Test]
        public async Task CreateOwnerAsync_UserExists_AddOwnerProfileToTheSameAccount()
        {
            var tenant = TenantBuilder.Build().Create();
            var updatedUser = OwnerBuilder.Build().WithTenantRole().Create();
            var address = _fixture.CreateAddress();
            _userRepositoryMock.Setup(r => r.GetByEmailAsync(tenant.Email)).ReturnsAsync(tenant);
            _userRepositoryMock
                .Setup(r => r.AddOwnerProfileAsync(tenant.Id, "Jeanne", "Martin", tenant.PhoneNumber, It.Is<OwnerProfile>(p => p.Address == address && p.Company == null)))
                .ReturnsAsync(updatedUser);

            var response = await _ownerService.CreateOwnerAsync("auth0", "Jeanne", "Martin", tenant.Email, tenant.PhoneNumber, address, null);

            response.Value.ShouldBe(updatedUser);
            _userRepositoryMock.Verify(r => r.AddAsync(It.IsAny<User>()), Times.Never);
        }

        [Test, AutoData]
        public async Task GetOwnerById_OwnerExists_ReturnOwner(Guid id)
        {
            var owner = OwnerBuilder
                .Build()
                .Create();

            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(id))
                .ReturnsAsync(owner);

            var response = await _ownerService.GetOwnerByIdAsync(id);

            response.Value.ShouldBe(owner);
        }

        [Test, AutoData]
        public async Task GetOwnerById_OwnerNotExist_ReturnFailure(Guid id)
        {
            User owner = null;

            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(id))
                .ReturnsAsync(owner);

            var response = await _ownerService.GetOwnerByIdAsync(id);

            response.IsSuccess.ShouldBeFalse();
            response.Error.ShouldBe(UserErrors.CouldNotFindUserWithId);
        }

        [Test, AutoData]
        public async Task UpdateOwnerAsync_OwnerExists_UpdateOwner(string firstName, string lastName)
        {
            var phoneNumber = _fixture.CreatePhoneNumber();
            var address = new Address("12 rue", null, "75000", "Paris", "France");
            var owner = OwnerBuilder.Build().Create();
            var updatedOwner = OwnerBuilder.Build().Create();

            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(owner.Id))
                .ReturnsAsync(owner);

            _userRepositoryMock
                .Setup(r => r.UpdateOwnerAsync(owner.Id, firstName, lastName, phoneNumber, address, new Company("SCI Les Lilas", "123456789", "Lyon")))
                .ReturnsAsync(updatedOwner);

            var response = await _ownerService.UpdateOwnerAsync(owner.Id, firstName, lastName, phoneNumber, address, new Company("SCI Les Lilas", "123456789", "Lyon"));

            response.Value.ShouldBe(updatedOwner);
        }

        [TestCase("SCI Les Lilas", "123456789", false)]
        [TestCase("SCI Les Lilas", "987654321", true)]
        [TestCase(null, null, true)]
        public async Task UpdateOwnerAsync_IbansIssued_LegalIdentityCannotChange(string? companyName, string? siren, bool isRefused)
        {
            var company = companyName == null ? null : new Company(companyName, siren!, "Lyon");
            var owner = OwnerBuilder.Build().WithCompany("SCI Les Lilas", "123456789").WithPaymentAccountId("acct_1")
                .WithFamilyAllowanceFundIban("cus_1", DateTimeOffset.UtcNow).Create();
            _userRepositoryMock.Setup(r => r.GetByIdAsync(owner.Id)).ReturnsAsync(owner);
            _userRepositoryMock
                .Setup(r => r.UpdateOwnerAsync(owner.Id, "Jeanne", "Martin", owner.PhoneNumber, owner.OwnerProfile.Address, company))
                .ReturnsAsync(owner);

            var response = await _ownerService.UpdateOwnerAsync(owner.Id, "Jeanne", "Martin", owner.PhoneNumber, owner.OwnerProfile.Address, company);

            response.IsSuccess.ShouldBe(!isRefused);
            if (isRefused)
                response.Error.ShouldBe(UserErrors.LegalIdentityLocked);
            _userRepositoryMock.Verify(r => r.AssignPaymentAccountAsync(It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);
        }

        [TestCase("SCI Les Lilas", "123456789", true)]
        [TestCase(null, null, false)]
        public async Task UpdateOwnerAsync_AccountNotActivated_NewIdentityRestartsTheAccount(string? companyName, string? siren, bool isRestarted)
        {
            var company = companyName == null ? null : new Company(companyName, siren!, "Lyon");
            var owner = OwnerBuilder.Build().WithPaymentAccountId("acct_1").Create();
            _userRepositoryMock.Setup(r => r.GetByIdAsync(owner.Id)).ReturnsAsync(owner);
            _userRepositoryMock
                .Setup(r => r.UpdateOwnerAsync(owner.Id, "Jeanne", "Martin", owner.PhoneNumber, owner.OwnerProfile.Address, company))
                .ReturnsAsync(owner);

            var response = await _ownerService.UpdateOwnerAsync(owner.Id, "Jeanne", "Martin", owner.PhoneNumber, owner.OwnerProfile.Address, company);

            response.IsSuccess.ShouldBeTrue();
            _userRepositoryMock.Verify(r => r.AssignPaymentAccountAsync(owner.Id, null), isRestarted ? Times.Once() : Times.Never());
        }

        [Test, AutoData]
        public async Task UpdateOwnerAsync_OwnerNotExist_ReturnFailure(Guid id, string firstName, string lastName)
        {
            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(id))
                .ReturnsAsync((User)null);

            var response = await _ownerService.UpdateOwnerAsync(id, firstName, lastName, _fixture.CreatePhoneNumber(), null, null);

            response.IsSuccess.ShouldBeFalse();
            response.Error.ShouldBe(UserErrors.CouldNotFindUserWithId);
        }
    }
}
