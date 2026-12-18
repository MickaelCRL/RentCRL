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
        private Mock<ITenantRepository> _tenantRepositoryMock;
        private Mock<IContractRepository> _contractRepositoryMock;
        private TenantService _tenantService;

        [SetUp]
        public void Setup()
        {
            _tenantRepositoryMock = new Mock<ITenantRepository>();
            _contractRepositoryMock = new Mock<IContractRepository>();
            _tenantService = new TenantService(_tenantRepositoryMock.Object, _contractRepositoryMock.Object);
        }

        [Test, AutoData]
        public async Task GetTenantByIdAsync_TenantExists_ReturnTenant(Guid id)
        {
            var tenant = TenantBuilder
                .Build()
                .WithId(id)
                .Create();

            _tenantRepositoryMock
                .Setup(r => r.GetByIdAsync(id))
                .ReturnsAsync(tenant);

            var response = await _tenantService.GetTenantByIdAsync(id);

            response.Value.ShouldBe(tenant);
        }

        [Test, AutoData]
        public async Task GetTenantByIdAsync_TenantNotExist_ReturnFailure(Guid id)
        {
            _tenantRepositoryMock
                .Setup(r => r.GetByIdAsync(id))
                .ReturnsAsync((Tenant)null);

            var response = await _tenantService.GetTenantByIdAsync(id);

            response.IsSuccess.ShouldBeFalse();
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

            _tenantRepositoryMock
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
            _tenantRepositoryMock.Verify(r => r.GetByIdsAsync(It.IsAny<List<Guid>>()), Times.Never);
        }
    }
}
