using AutoFixture;
using AutoFixture.NUnit3;
using Moq;
using RentCRL.Domain.Emails;
using RentCRL.Application.Invitations;
using RentCRL.Domain.Base;
using RentCRL.Domain.Contracts;
using RentCRL.Domain.Properties;
using RentCRL.Domain.Results;
using RentCRL.Domain.Users;
using RentCRL.Tests.Utils;
using Shouldly;

namespace RentCRL.Application.Tests.Unit.Invitations
{
    public class InvitationServiceTests
    {
        private const string AppBaseUrl = "https://app.rentcrl.test/";

        private Mock<IGuidProvider> _guidProviderMock;
        private Mock<IDateTimeProvider> _dateTimeProviderMock;
        private Mock<IContractRepository> _contractRepositoryMock;
        private Mock<IPropertyRepository> _propertyRepositoryMock;
        private Mock<IUserRepository> _userRepositoryMock;
        private Mock<IEmailService> _emailServiceMock;
        private InvitationService _invitationService;
        private Fixture _fixture;

        [SetUp]
        public void SetUp()
        {
            _guidProviderMock = new Mock<IGuidProvider>();
            _dateTimeProviderMock = new Mock<IDateTimeProvider>();
            _contractRepositoryMock = new Mock<IContractRepository>();
            _propertyRepositoryMock = new Mock<IPropertyRepository>();
            _userRepositoryMock = new Mock<IUserRepository>();
            _dateTimeProviderMock.Setup(p => p.UtcNow).Returns(new DateTimeOffset(2026, 3, 10, 9, 0, 0, TimeSpan.Zero));
            _emailServiceMock = new Mock<IEmailService>();
            _fixture = new Fixture();

            _invitationService = new InvitationService(
                _guidProviderMock.Object,
                _dateTimeProviderMock.Object,
                _contractRepositoryMock.Object,
                _propertyRepositoryMock.Object,
                _userRepositoryMock.Object,
                _emailServiceMock.Object,
                new InvitationSettings { AppBaseUrl = AppBaseUrl }
            );
        }

        #region SendTenantInvitationAsync

        [Test]
        public async Task SendTenantInvitationAsync_PendingContract_SendEmailWithInvitationLink()
        {
            var owner = OwnerBuilder.Build().Create();
            var property = PropertyBuilder.Build().WithOwnerId(owner.Id).WithName("Appartement Lyon").Create();
            var contract = ContractBuilder.Build()
                .WithOwnerId(owner.Id)
                .WithPropertyId(property.Id)
                .WithTenantId(null)
                .Create();

            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contract.Id)).ReturnsAsync(contract);
            _userRepositoryMock.Setup(r => r.GetByIdAsync(owner.Id)).ReturnsAsync(owner);
            _propertyRepositoryMock.Setup(r => r.GetByIdAsync(property.Id)).ReturnsAsync(property);

            EmailMessage sentMessage = null;
            _emailServiceMock
                .Setup(s => s.SendEmailAsync(It.IsAny<EmailMessage>()))
                .Callback((EmailMessage message) => { sentMessage = message; })
                .ReturnsAsync(Result.Success());

            var response = await _invitationService.SendTenantInvitationAsync(owner.Id, contract.Id);

            response.IsSuccess.ShouldBeTrue();
            sentMessage.ShouldNotBeNull();
            sentMessage.ToEmail.ShouldBe(contract.TenantEmail);
            sentMessage.HtmlContent.ShouldContain($"https://app.rentcrl.test/invite?contractId={contract.Id}");
            sentMessage.HtmlContent.ShouldContain("Appartement Lyon");
        }

        [Test, AutoData]
        public async Task SendTenantInvitationAsync_ContractNotExist_ReturnFailure(Guid ownerId, Guid contractId)
        {
            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contractId)).ReturnsAsync((Contract)null);

            var response = await _invitationService.SendTenantInvitationAsync(ownerId, contractId);

            response.IsSuccess.ShouldBeFalse();
            response.Error.ShouldBe(ContractErrors.CouldNotFoundContractById);
        }

        [Test, AutoData]
        public async Task SendTenantInvitationAsync_ContractOfAnotherOwner_ReturnFailureAndNoEmail(Guid ownerId)
        {
            var contract = ContractBuilder.Build().WithTenantId(null).Create();
            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contract.Id)).ReturnsAsync(contract);

            var response = await _invitationService.SendTenantInvitationAsync(ownerId, contract.Id);

            response.IsSuccess.ShouldBeFalse();
            response.Error.ShouldBe(ContractErrors.ContractDoesNotBelongToOwner);
            _emailServiceMock.Verify(s => s.SendEmailAsync(It.IsAny<EmailMessage>()), Times.Never);
        }

        [Test, AutoData]
        public async Task SendTenantInvitationAsync_TenantAlreadyAssigned_ReturnFailure(Guid ownerId, Guid tenantId)
        {
            var contract = ContractBuilder.Build().WithOwnerId(ownerId).WithTenantId(tenantId).Create();
            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contract.Id)).ReturnsAsync(contract);

            var response = await _invitationService.SendTenantInvitationAsync(ownerId, contract.Id);

            response.IsSuccess.ShouldBeFalse();
            response.Error.ShouldBe(ContractErrors.TenantAlreadyAssigned);
        }

        #endregion

        #region GetTenantInvitationAsync

        [Test]
        public async Task GetTenantInvitationAsync_EmailMismatch_ReturnFailure()
        {
            var contract = ContractBuilder.Build().WithTenantEmail("tenant@example.com").Create();
            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contract.Id)).ReturnsAsync(contract);

            var response = await _invitationService.GetTenantInvitationAsync(contract.Id, "attacker@example.com");

            response.IsSuccess.ShouldBeFalse();
            response.Error.ShouldBe(ContractErrors.InvitationEmailMismatch);
        }

        [Test]
        public async Task GetTenantInvitationAsync_NewTenant_ReturnInvitationRequiringProfile()
        {
            var owner = OwnerBuilder.Build().Create();
            var property = PropertyBuilder.Build().WithOwnerId(owner.Id).Create();
            var contract = ContractBuilder.Build()
                .WithOwnerId(owner.Id)
                .WithPropertyId(property.Id)
                .WithTenantId(null)
                .WithTenantEmail("tenant@example.com")
                .Create();

            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contract.Id)).ReturnsAsync(contract);
            _userRepositoryMock.Setup(r => r.GetByIdAsync(owner.Id)).ReturnsAsync(owner);
            _propertyRepositoryMock.Setup(r => r.GetByIdAsync(property.Id)).ReturnsAsync(property);

            var response = await _invitationService.GetTenantInvitationAsync(contract.Id, "Tenant@Example.com");

            response.IsSuccess.ShouldBeTrue();
            response.Value.PropertyName.ShouldBe(property.Name);
            response.Value.OwnerFullName.ShouldBe(owner.LandlordName);
            response.Value.IsAccepted.ShouldBeFalse();
            response.Value.RequiresProfile.ShouldBeTrue();
        }

        #endregion

        #region GetPendingInvitationsAsync

        [Test]
        public async Task GetPendingInvitationsAsync_PendingContract_ReturnInvitation()
        {
            var owner = OwnerBuilder.Build().Create();
            var property = PropertyBuilder.Build().WithOwnerId(owner.Id).Create();
            var contract = ContractBuilder.Build().WithOwnerId(owner.Id).WithPropertyId(property.Id).WithTenantId(null).Create();
            _contractRepositoryMock.Setup(r => r.GetPendingContractsByTenantEmailAsync(contract.TenantEmail)).ReturnsAsync([contract]);
            _userRepositoryMock.Setup(r => r.GetByIdAsync(owner.Id)).ReturnsAsync(owner);
            _propertyRepositoryMock.Setup(r => r.GetByIdAsync(property.Id)).ReturnsAsync(property);

            var response = await _invitationService.GetPendingInvitationsAsync(contract.TenantEmail);

            var invitation = response.Value.ShouldHaveSingleItem();
            invitation.ContractId.ShouldBe(contract.Id);
            invitation.PropertyName.ShouldBe(property.Name);
            invitation.IsAccepted.ShouldBeFalse();
        }

        [Test]
        public async Task GetPendingInvitationsAsync_NoInvitation_ReturnEmptyList()
        {
            var response = await _invitationService.GetPendingInvitationsAsync("tenant@example.com");

            response.Value.ShouldBeEmpty();
        }

        #endregion

        #region AcceptTenantInvitationAsync

        [Test, AutoData]
        public async Task AcceptTenantInvitationAsync_NewTenant_CreateTenantAndAssignContract(Guid tenantId, string auth0Id)
        {
            var email = "tenant@example.com";
            var phoneNumber = _fixture.CreatePhoneNumber();
            var contract = ContractBuilder.Build().WithTenantId(null).WithTenantEmail(email).Create();

            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contract.Id)).ReturnsAsync(contract);
            _guidProviderMock.Setup(p => p.NewGuid()).Returns(tenantId);
            _userRepositoryMock
                .Setup(r => r.AddAsync(It.IsAny<User>()))
                .ReturnsAsync((User tenant) => tenant);

            var response = await _invitationService.AcceptTenantInvitationAsync(contract.Id, auth0Id, email, "Jean", "Dupont", phoneNumber);

            response.IsSuccess.ShouldBeTrue();
            response.Value.Id.ShouldBe(tenantId);
            response.Value.Email.ShouldBe(email);
            _contractRepositoryMock.Verify(r => r.AssignTenantAsync(contract.Id, tenantId), Times.Once);
        }

        [Test, AutoData]
        public async Task AcceptTenantInvitationAsync_NewTenantWithoutProfile_ReturnFailure(string auth0Id)
        {
            var email = "tenant@example.com";
            var contract = ContractBuilder.Build().WithTenantId(null).WithTenantEmail(email).Create();
            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contract.Id)).ReturnsAsync(contract);

            var response = await _invitationService.AcceptTenantInvitationAsync(contract.Id, auth0Id, email, null, null, null);

            response.IsSuccess.ShouldBeFalse();
            response.Error.ShouldBe(UserErrors.TenantProfileRequired);
            _contractRepositoryMock.Verify(r => r.AssignTenantAsync(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
        }

        [Test, AutoData]
        public async Task AcceptTenantInvitationAsync_ExistingTenant_AssignContractWithoutCreatingTenant(string auth0Id)
        {
            var tenant = TenantBuilder.Build().Create();
            var contract = ContractBuilder.Build().WithTenantId(null).WithTenantEmail(tenant.Email).Create();

            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contract.Id)).ReturnsAsync(contract);
            _userRepositoryMock.Setup(r => r.GetByEmailAsync(tenant.Email)).ReturnsAsync(tenant);

            var response = await _invitationService.AcceptTenantInvitationAsync(contract.Id, auth0Id, tenant.Email, null, null, null);

            response.IsSuccess.ShouldBeTrue();
            _contractRepositoryMock.Verify(r => r.AssignTenantAsync(contract.Id, tenant.Id), Times.Once);
            _userRepositoryMock.Verify(r => r.AddAsync(It.IsAny<User>()), Times.Never);
        }

        [Test]
        public async Task AcceptTenantInvitationAsync_PendingContract_StoreAgreementDate()
        {
            var now = new DateTimeOffset(2026, 3, 10, 9, 0, 0, TimeSpan.Zero);
            var tenant = TenantBuilder.Build().Create();
            var contract = ContractBuilder.Build().WithTenantId(null).WithTenantEmail(tenant.Email).Create();
            _dateTimeProviderMock.Setup(p => p.UtcNow).Returns(now);
            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contract.Id)).ReturnsAsync(contract);
            _userRepositoryMock.Setup(r => r.GetByEmailAsync(tenant.Email)).ReturnsAsync(tenant);

            await _invitationService.AcceptTenantInvitationAsync(contract.Id, "auth0", tenant.Email, null, null, null);

            _contractRepositoryMock.Verify(r => r.AcceptElectronicReceiptAsync(contract.Id, now), Times.Once);
        }

        [Test, AutoData]
        public async Task AcceptTenantInvitationAsync_AlreadyAcceptedBySameTenant_ReturnTenant(string auth0Id)
        {
            var tenant = TenantBuilder.Build().Create();
            var contract = ContractBuilder.Build().WithTenantId(tenant.Id).WithTenantEmail(tenant.Email).Create();

            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contract.Id)).ReturnsAsync(contract);
            _userRepositoryMock.Setup(r => r.GetByEmailAsync(tenant.Email)).ReturnsAsync(tenant);

            var response = await _invitationService.AcceptTenantInvitationAsync(contract.Id, auth0Id, tenant.Email, null, null, null);

            response.IsSuccess.ShouldBeTrue();
            response.Value.ShouldBe(tenant);
            _contractRepositoryMock.Verify(r => r.AssignTenantAsync(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
        }

        // Someone who rents out a place can also be the tenant of another owner
        [Test]
        public async Task AcceptTenantInvitationAsync_UserIsOwner_AddTenantRole()
        {
            var owner = OwnerBuilder.Build().Create();
            var updatedUser = OwnerBuilder.Build().WithId(owner.Id).WithTenantRole().Create();
            var contract = ContractBuilder.Build().WithTenantId(null).WithTenantEmail(owner.Email).Create();
            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contract.Id)).ReturnsAsync(contract);
            _userRepositoryMock.Setup(r => r.GetByEmailAsync(owner.Email)).ReturnsAsync(owner);
            _userRepositoryMock.Setup(r => r.AddTenantRoleAsync(owner.Id)).ReturnsAsync(updatedUser);

            var response = await _invitationService.AcceptTenantInvitationAsync(contract.Id, "auth0", owner.Email, null, null, null);

            response.Value.ShouldBe(updatedUser);
            _contractRepositoryMock.Verify(r => r.AssignTenantAsync(contract.Id, owner.Id), Times.Once);
        }

        [Test]
        public async Task AcceptTenantInvitationAsync_OwnContract_ReturnFailure()
        {
            var owner = OwnerBuilder.Build().Create();
            var contract = ContractBuilder.Build().WithOwnerId(owner.Id).WithTenantId(null).WithTenantEmail(owner.Email).Create();
            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contract.Id)).ReturnsAsync(contract);
            _userRepositoryMock.Setup(r => r.GetByEmailAsync(owner.Email)).ReturnsAsync(owner);

            var response = await _invitationService.AcceptTenantInvitationAsync(contract.Id, "auth0", owner.Email, null, null, null);

            response.Error.ShouldBe(ContractErrors.OwnerCannotBeTenant);
            _userRepositoryMock.Verify(r => r.AddTenantRoleAsync(It.IsAny<Guid>()), Times.Never);
            _contractRepositoryMock.Verify(r => r.AssignTenantAsync(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
        }

        [Test, AutoData]
        public async Task AcceptTenantInvitationAsync_EmailMismatch_ReturnFailure(string auth0Id)
        {
            var contract = ContractBuilder.Build().WithTenantId(null).WithTenantEmail("tenant@example.com").Create();
            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contract.Id)).ReturnsAsync(contract);

            var response = await _invitationService.AcceptTenantInvitationAsync(contract.Id, auth0Id, "attacker@example.com", "Jean", "Dupont", _fixture.CreatePhoneNumber());

            response.IsSuccess.ShouldBeFalse();
            response.Error.ShouldBe(ContractErrors.InvitationEmailMismatch);
            _contractRepositoryMock.Verify(r => r.AssignTenantAsync(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
        }

        #endregion
    }
}
