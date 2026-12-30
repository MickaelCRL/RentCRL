using AutoFixture.NUnit3;
using Moq;
using RentCRL.Application.Users;
using RentCRL.Domain.Contracts;
using RentCRL.Domain.Users;
using RentCRL.Tests.Utils;
using Shouldly;

namespace RentCRL.Application.Tests.Unit.Users
{
    public class TenantServiceTests
    {
        private Mock<IUserRepository> _userRepositoryMock;
        private Mock<IContractRepository> _contractRepositoryMock;
        private TenantService _tenantService;

        [SetUp]
        public void Setup()
        {
            _userRepositoryMock = new Mock<IUserRepository>();
            _contractRepositoryMock = new Mock<IContractRepository>();
            _tenantService = new TenantService(_userRepositoryMock.Object, _contractRepositoryMock.Object);
        }

        [Test, AutoData]
        public async Task GetTenantByIdAsync_TenantExists_ReturnTenant(Guid id)
        {
            var tenant = TenantBuilder
                .Build()
                .WithId(id)
                .Create();

            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(id))
                .ReturnsAsync(tenant);

            var response = await _tenantService.GetTenantByIdAsync(id);

            response.Value.ShouldBe(tenant);
        }

        [Test, AutoData]
        public async Task GetTenantByIdAsync_TenantNotExist_ReturnFailure(Guid id)
        {
            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(id))
                .ReturnsAsync((User)null);

            var response = await _tenantService.GetTenantByIdAsync(id);

            response.IsSuccess.ShouldBeFalse();
            response.Error.ShouldBe(UserErrors.CouldNotFindUserWithId);
        }

        [Test]
        public async Task GetTenantByIdAsync_UserIsOnlyOwner_ReturnFailure()
        {
            var owner = OwnerBuilder.Build().Create();
            _userRepositoryMock.Setup(r => r.GetByIdAsync(owner.Id)).ReturnsAsync(owner);

            var response = await _tenantService.GetTenantByIdAsync(owner.Id);

            response.Error.ShouldBe(UserErrors.CouldNotFindUserWithId);
        }

        [Test, AutoData]
        public async Task GetTenantsByOwnerIdAsync_ContractsWithTenants_ReturnDistinctTenants(Guid ownerId, Guid tenantId)
        {
            var contracts = new List<Contract>
            {
                ContractBuilder.Build().WithOwnerId(ownerId).WithTenantId(tenantId).Create(),
                ContractBuilder.Build().WithOwnerId(ownerId).WithTenantId(tenantId).Create(),
                ContractBuilder.Build().WithOwnerId(ownerId).WithTenantId(null).Create()
            };

            var tenant = TenantBuilder
                .Build()
                .WithId(tenantId)
                .Create();

            _contractRepositoryMock
                .Setup(r => r.GetContractsByOwnerIdAsync(ownerId))
                .ReturnsAsync(contracts);

            _userRepositoryMock
                .Setup(r => r.GetByIdsAsync(It.Is<List<Guid>>(ids => ids.Count == 1 && ids[0] == tenantId)))
                .ReturnsAsync([tenant]);

            var response = await _tenantService.GetTenantsByOwnerIdAsync(ownerId);

            response.IsSuccess.ShouldBeTrue();
            response.Value.ShouldHaveSingleItem().ShouldBe(tenant);
        }

        [Test, AutoData]
        public async Task GetTenantsByOwnerIdAsync_NoTenantAssigned_ReturnEmptyList(Guid ownerId)
        {
            var contracts = new List<Contract>
            {
                ContractBuilder.Build().WithOwnerId(ownerId).WithTenantId(null).Create()
            };

            _contractRepositoryMock
                .Setup(r => r.GetContractsByOwnerIdAsync(ownerId))
                .ReturnsAsync(contracts);

            var response = await _tenantService.GetTenantsByOwnerIdAsync(ownerId);

            response.IsSuccess.ShouldBeTrue();
            response.Value.ShouldBeEmpty();
            _userRepositoryMock.Verify(r => r.GetByIdsAsync(It.IsAny<List<Guid>>()), Times.Never);
        }

        [Test, AutoData]
        public async Task UpdateTenantAsync_TenantExists_UpdateTenant(string firstName, string lastName, string phoneNumber)
        {
            var tenant = TenantBuilder.Build().Create();
            var updatedTenant = TenantBuilder.Build().Create();

            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(tenant.Id))
                .ReturnsAsync(tenant);

            _userRepositoryMock
                .Setup(r => r.UpdateUserAsync(tenant.Id, firstName, lastName, phoneNumber))
                .ReturnsAsync(updatedTenant);

            var response = await _tenantService.UpdateTenantAsync(tenant.Id, firstName, lastName, phoneNumber);

            response.Value.ShouldBe(updatedTenant);
        }

        [Test, AutoData]
        public async Task UpdateTenantAsync_TenantNotExist_ReturnFailure(Guid id, string firstName, string lastName, string phoneNumber)
        {
            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(id))
                .ReturnsAsync((User)null);

            var response = await _tenantService.UpdateTenantAsync(id, firstName, lastName, phoneNumber);

            response.IsSuccess.ShouldBeFalse();
            response.Error.ShouldBe(UserErrors.CouldNotFindUserWithId);
        }
    }
}
