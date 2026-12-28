using AutoFixture.NUnit3;
using Moq;
using RentCRL.Application.Contracts;
using RentCRL.Domain.Base;
using RentCRL.Domain.Contracts;
using RentCRL.Domain.Properties;
using RentCRL.Domain.RentPayments;
using RentCRL.Domain.Users;
using RentCRL.Tests.Utils;
using Shouldly;

namespace RentCRL.Application.Tests.Unit.Contracts
{
    public class ContractServiceTests
    {
        private Mock<IGuidProvider> _guidProviderMock;
        private Mock<IContractRepository> _contractRepositoryMock;
        private Mock<IPropertyRepository> _propertyRepositoryMock;
        private Mock<IOwnerRepository> _ownerRepositoryMock;
        private Mock<IRentPaymentRepository> _rentPaymentRepositoryMock;
        private ContractService _contractService;

        [SetUp]
        public void SetUp()
        {
            _guidProviderMock = new Mock<IGuidProvider>();
            _contractRepositoryMock = new Mock<IContractRepository>();
            _propertyRepositoryMock = new Mock<IPropertyRepository>();
            _ownerRepositoryMock = new Mock<IOwnerRepository>();
            _rentPaymentRepositoryMock = new Mock<IRentPaymentRepository>();
            _contractService = new ContractService(
                _guidProviderMock.Object,
                _contractRepositoryMock.Object,
                _propertyRepositoryMock.Object,
                _ownerRepositoryMock.Object,
                _rentPaymentRepositoryMock.Object
            );
        }

        [Test, AutoData]
        public async Task DeleteContractByIdAsync_ContractExist_DeleteContract(Guid id)
        {
            var contract = ContractBuilder.Build()
                .WithId(id)
                .Create();

            _contractRepositoryMock
               .Setup(r => r.GetByIdAsync(id))
               .ReturnsAsync(contract);

            var response = await _contractService.DeleteContractByIdAsync(id);

            _contractRepositoryMock.Verify(r => r.DeleteAsync(id), Times.Once);
            response.IsSuccess.ShouldBeTrue();
        }

        [Test, AutoData]
        public async Task DeleteContractByIdAsync_ContractHasRentPayments_ReturnContractHasRentPayments(Guid id)
        {
            var contract = ContractBuilder.Build()
                .WithId(id)
                .Create();

            var rentPayment = new RentPayment(
                Guid.NewGuid(), id, contract.OwnerId, Guid.NewGuid(), contract.PropertyId, "2026-03",
                new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 3, 31, 0, 0, 0, TimeSpan.Zero),
                800m, 50m, 0m, new DateTimeOffset(2026, 3, 3, 0, 0, 0, TimeSpan.Zero)
            );

            _contractRepositoryMock
               .Setup(r => r.GetByIdAsync(id))
               .ReturnsAsync(contract);

            _rentPaymentRepositoryMock
               .Setup(r => r.GetByContractIdAsync(id))
               .ReturnsAsync([rentPayment]);

            var response = await _contractService.DeleteContractByIdAsync(id);

            _contractRepositoryMock.Verify(r => r.DeleteAsync(It.IsAny<Guid>()), Times.Never);
            response.IsSuccess.ShouldBeFalse();
            response.Error.ShouldBe(ContractErrors.ContractHasRentPayments);
        }

        [Test, AutoData]
        public async Task DeleteContractByIdAsync_ContractNotExist_ReturnSuccess(Guid id)
        {
            _contractRepositoryMock
               .Setup(r => r.GetByIdAsync(id))
               .ReturnsAsync((Contract)null!);

            var response = await _contractService.DeleteContractByIdAsync(id);

            _contractRepositoryMock.Verify(r => r.DeleteAsync(id), Times.Never);
            response.IsSuccess.ShouldBeTrue();
        }

        [Test, AutoData]
        public async Task CreateContractAsync_ContractNotExist_CreateContract(
            Guid id, Guid ownerId, Guid propertyId, Guid? tenantId, string tenantEmail,
            decimal deposit, decimal familyAllowanceFundAmount, string note)
        {
            // Arrange
            decimal rent = 1000;
            decimal charges = 80;
            var startDate = DateTimeOffset.UtcNow;
            DateTimeOffset? endDate = startDate.AddYears(1);
            _guidProviderMock
                .Setup(p => p.NewGuid())
                .Returns(id);

            Contract? contractCreated = null;

            _contractRepositoryMock
                .Setup(r => r.AddAsync(It.IsAny<Contract>()))
                .Callback((Contract contract) => { contractCreated = contract; })
                .ReturnsAsync(() => contractCreated!);

            // Act
            await _contractService.CreateContractAsync(ownerId, propertyId, tenantId, tenantEmail, rent, charges, deposit, familyAllowanceFundAmount, startDate, endDate, note);

            // Assert
            contractCreated.ShouldNotBeNull();
            contractCreated.Id.ShouldBe(id);
            contractCreated.OwnerId.ShouldBe(ownerId);
            contractCreated.PropertyId.ShouldBe(propertyId);
            contractCreated.TenantId.ShouldBe(tenantId);
            contractCreated.TenantEmail.ShouldBe(tenantEmail);
            contractCreated.Rent.ShouldBe(rent);
            contractCreated.Charges.ShouldBe(charges);
            contractCreated.Deposit.ShouldBe(deposit);
            contractCreated.FamilyAllowanceFundAmount.ShouldBe(familyAllowanceFundAmount);
            contractCreated.StartDate.ShouldBe(startDate);
            contractCreated.EndDate.ShouldBe(endDate);
            contractCreated.Note.ShouldBe(note);
        }

        [Test, AutoData]
        public async Task GetContractsByOwnerIdAsync_ContractExist_ReturnContract(Guid ownerId)
        {
            var contract = ContractBuilder
                .Build()
                .WithOwnerId(ownerId)
                .Create();

            var contracts = new List<Contract> { contract };

            _contractRepositoryMock
                .Setup(r => r.GetContractsByOwnerIdAsync(ownerId))
                .ReturnsAsync(contracts);

            var response = await _contractService.GetContractsByOwnerIdAsync(ownerId);

            response.Value.ShouldBe(contracts);
        }

        [Test, AutoData]
        public async Task GetContractsByOwnerIdAsync_ContractNotExist_ReturnEmptyList(Guid ownerId)
        {
            var contracts = new List<Contract>();

            _contractRepositoryMock
                .Setup(r => r.GetContractsByOwnerIdAsync(ownerId))
                .ReturnsAsync(contracts);

            var response = await _contractService.GetContractsByOwnerIdAsync(ownerId);

            response.IsSuccess.ShouldBeTrue();
            response.Value.ShouldBeEmpty();
        }

        [Test, AutoData]
        public async Task GetTenantContractsAsync_ContractExist_ReturnContractWithPropertyAndOwner(Guid tenantId, Guid ownerId, Guid propertyId)
        {
            var contract = ContractBuilder.Build()
                .WithTenantId(tenantId)
                .WithOwnerId(ownerId)
                .WithPropertyId(propertyId)
                .Create();

            var property = PropertyBuilder.Build()
                .WithId(propertyId)
                .WithOwnerId(ownerId)
                .Create();

            var owner = OwnerBuilder.Build()
                .WithId(ownerId)
                .Create();

            _contractRepositoryMock
                .Setup(r => r.GetContractsByTenantIdAsync(tenantId))
                .ReturnsAsync([contract]);

            _propertyRepositoryMock
                .Setup(r => r.GetByIdAsync(propertyId))
                .ReturnsAsync(property);

            _ownerRepositoryMock
                .Setup(r => r.GetByIdAsync(ownerId))
                .ReturnsAsync(owner);

            var response = await _contractService.GetTenantContractsAsync(tenantId);

            response.IsSuccess.ShouldBeTrue();
            var tenantContract = response.Value.ShouldHaveSingleItem();
            tenantContract.ContractId.ShouldBe(contract.Id);
            tenantContract.Rent.ShouldBe(contract.Rent);
            tenantContract.FamilyAllowanceFundAmount.ShouldBe(contract.FamilyAllowanceFundAmount);
            tenantContract.PropertyName.ShouldBe(property.Name);
            tenantContract.PropertyAddress.ShouldBe(property.Address);
            tenantContract.OwnerFirstName.ShouldBe(owner.FirstName);
            tenantContract.OwnerLastName.ShouldBe(owner.LastName);
            tenantContract.OwnerEmail.ShouldBe(owner.Email);
            tenantContract.OwnerAddress.ShouldBe(owner.Address);
        }

        [Test, AutoData]
        public async Task GetTenantContractsAsync_ContractNotExist_ReturnEmptyList(Guid tenantId)
        {
            _contractRepositoryMock
                .Setup(r => r.GetContractsByTenantIdAsync(tenantId))
                .ReturnsAsync(new List<Contract>());

            var response = await _contractService.GetTenantContractsAsync(tenantId);

            response.IsSuccess.ShouldBeTrue();
            response.Value.ShouldBeEmpty();
        }

        [Test, AutoData]
        public async Task GetTenantContractsAsync_PropertyNotExist_ReturnFailure(Guid tenantId)
        {
            var contract = ContractBuilder.Build()
                .WithTenantId(tenantId)
                .Create();

            _contractRepositoryMock
                .Setup(r => r.GetContractsByTenantIdAsync(tenantId))
                .ReturnsAsync([contract]);

            _propertyRepositoryMock
                .Setup(r => r.GetByIdAsync(contract.PropertyId))
                .ReturnsAsync((Property)null);

            var response = await _contractService.GetTenantContractsAsync(tenantId);

            response.IsSuccess.ShouldBeFalse();
            response.Error.ShouldBe(PropertyErrors.CouldNotFoundPropertyById);
        }

        [Test, AutoData]
        public async Task GetTenantContractsAsync_OwnerNotExist_ReturnFailure(Guid tenantId)
        {
            var contract = ContractBuilder.Build()
                .WithTenantId(tenantId)
                .Create();

            var property = PropertyBuilder.Build()
                .WithId(contract.PropertyId)
                .Create();

            _contractRepositoryMock
                .Setup(r => r.GetContractsByTenantIdAsync(tenantId))
                .ReturnsAsync([contract]);

            _propertyRepositoryMock
                .Setup(r => r.GetByIdAsync(contract.PropertyId))
                .ReturnsAsync(property);

            _ownerRepositoryMock
                .Setup(r => r.GetByIdAsync(contract.OwnerId))
                .ReturnsAsync((Owner)null);

            var response = await _contractService.GetTenantContractsAsync(tenantId);

            response.IsSuccess.ShouldBeFalse();
            response.Error.ShouldBe(UserErrors.CouldNotFindUserWithId);
        }

        [Test]
        public async Task UpdateContractAsync_ContractExists_UpdateContract()
        {
            var contract = SetupContract(tenantId: Guid.NewGuid());
            var endDate = new DateTimeOffset(2026, 6, 30, 0, 0, 0, TimeSpan.Zero);
            var updatedContract = ContractBuilder.Build().Create();

            _contractRepositoryMock
                .Setup(r => r.UpdateContractAsync(contract.Id, contract.TenantEmail, 900m, 60m, 800m, 100m, endDate, "note"))
                .ReturnsAsync(updatedContract);

            var response = await _contractService.UpdateContractAsync(contract.Id, contract.TenantEmail, 900m, 60m, 800m, 100m, endDate, "note");

            response.IsSuccess.ShouldBeTrue();
            response.Value.ShouldBe(updatedContract);
        }

        [Test, AutoData]
        public async Task UpdateContractAsync_ContractNotExist_ReturnFailure(Guid id)
        {
            _contractRepositoryMock
                .Setup(r => r.GetByIdAsync(id))
                .ReturnsAsync((Contract)null!);

            var response = await _contractService.UpdateContractAsync(id, "tenant@example.com", 900m, 60m, 800m, 0m, null, "note");

            response.Error.ShouldBe(ContractErrors.CouldNotFoundContractById);
        }

        [Test]
        public async Task UpdateContractAsync_EmailChangedWithoutTenant_UpdateContract()
        {
            var contract = SetupContract(tenantId: null);

            var response = await _contractService.UpdateContractAsync(contract.Id, "new@example.com", 900m, 60m, 800m, 0m, null, "note");

            response.IsSuccess.ShouldBeTrue();
            _contractRepositoryMock.Verify(r => r.UpdateContractAsync(contract.Id, "new@example.com", 900m, 60m, 800m, 0m, null, "note"), Times.Once);
        }

        [Test]
        public async Task UpdateContractAsync_EmailChangedWithTenant_ReturnTenantAlreadyAssigned()
        {
            var contract = SetupContract(tenantId: Guid.NewGuid());

            var response = await _contractService.UpdateContractAsync(contract.Id, "new@example.com", 900m, 60m, 800m, 0m, null, "note");

            response.Error.ShouldBe(ContractErrors.TenantAlreadyAssigned);
            VerifyContractNotUpdated();
        }

        [Test]
        public async Task UpdateContractAsync_EndDateBeforeStartDate_ReturnFailure()
        {
            var contract = SetupContract(tenantId: Guid.NewGuid());

            var response = await _contractService.UpdateContractAsync(contract.Id, contract.TenantEmail, 900m, 60m, 800m, 0m, contract.StartDate, "note");

            response.Error.ShouldBe(ContractErrors.EndDateBeforeStartDate);
            VerifyContractNotUpdated();
        }

        [Test]
        public async Task UpdateContractAsync_RentPaidAfterEndDate_ReturnFailure()
        {
            var contract = SetupContract(tenantId: Guid.NewGuid());
            SetupMarchRentPayment(contract);
            var endDate = new DateTimeOffset(2026, 3, 30, 0, 0, 0, TimeSpan.Zero);

            var response = await _contractService.UpdateContractAsync(contract.Id, contract.TenantEmail, 900m, 60m, 800m, 0m, endDate, "note");

            response.Error.ShouldBe(ContractErrors.ContractHasRentPaymentsAfterEndDate);
            VerifyContractNotUpdated();
        }

        [Test]
        public async Task UpdateContractAsync_EndDateOnLastPaidDay_UpdateContract()
        {
            var contract = SetupContract(tenantId: Guid.NewGuid());
            SetupMarchRentPayment(contract);
            var endDate = new DateTimeOffset(2026, 3, 31, 0, 0, 0, TimeSpan.Zero);

            var response = await _contractService.UpdateContractAsync(contract.Id, contract.TenantEmail, 900m, 60m, 800m, 0m, endDate, "note");

            response.IsSuccess.ShouldBeTrue();
        }

        private Contract SetupContract(Guid? tenantId)
        {
            var contract = ContractBuilder.Build()
                .WithTenantId(tenantId)
                .WithDates(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), null)
                .Create();

            _contractRepositoryMock
                .Setup(r => r.GetByIdAsync(contract.Id))
                .ReturnsAsync(contract);

            return contract;
        }

        private void SetupMarchRentPayment(Contract contract)
        {
            var rentPayment = new RentPayment(
                Guid.NewGuid(), contract.Id, contract.OwnerId, contract.TenantId!.Value, contract.PropertyId, "2026-03",
                new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 3, 31, 0, 0, 0, TimeSpan.Zero),
                800m, 50m, 0m, new DateTimeOffset(2026, 3, 3, 0, 0, 0, TimeSpan.Zero)
            );

            _rentPaymentRepositoryMock
                .Setup(r => r.GetByContractIdAsync(contract.Id))
                .ReturnsAsync([rentPayment]);
        }

        private void VerifyContractNotUpdated()
        {
            _contractRepositoryMock.Verify(r => r.UpdateContractAsync(
                It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<decimal>(), It.IsAny<decimal>(),
                It.IsAny<decimal>(), It.IsAny<DateTimeOffset?>(), It.IsAny<string>()), Times.Never);
        }
    }
}
