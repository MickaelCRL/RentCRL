using AutoFixture.NUnit3;
using Moq;
using RentCRL.Application.Contracts;
using RentCRL.Domain.BankTransfers;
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
        private Mock<IUserRepository> _userRepositoryMock;
        private Mock<IRentPaymentRepository> _rentPaymentRepositoryMock;
        private Mock<IBankTransferRepository> _bankTransferRepositoryMock;
        private Mock<IDateTimeProvider> _dateTimeProviderMock;
        private ContractService _contractService;

        [SetUp]
        public void SetUp()
        {
            _guidProviderMock = new Mock<IGuidProvider>();
            _contractRepositoryMock = new Mock<IContractRepository>();
            _propertyRepositoryMock = new Mock<IPropertyRepository>();
            _userRepositoryMock = new Mock<IUserRepository>();
            _rentPaymentRepositoryMock = new Mock<IRentPaymentRepository>();
            _bankTransferRepositoryMock = new Mock<IBankTransferRepository>();
            _dateTimeProviderMock = new Mock<IDateTimeProvider>();
            _dateTimeProviderMock.Setup(p => p.UtcNow).Returns(new DateTimeOffset(2026, 3, 10, 9, 0, 0, TimeSpan.Zero));
            _guidProviderMock.Setup(p => p.NewGuid()).Returns(Guid.NewGuid);
            _contractService = new ContractService(
                _guidProviderMock.Object,
                _contractRepositoryMock.Object,
                _propertyRepositoryMock.Object,
                _userRepositoryMock.Object,
                _rentPaymentRepositoryMock.Object,
                _bankTransferRepositoryMock.Object,
                _dateTimeProviderMock.Object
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
                id, contract.OwnerId, Guid.NewGuid(), contract.PropertyId, Guid.NewGuid(), new RentPeriod(2026, 3),
                new DateOnly(2026, 3, 1),
                new DateOnly(2026, 3, 31),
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

        [TestCase(false, 1)]
        [TestCase(true, 0)]
        public async Task AcceptTermsAsync_OwnContract_KeepFirstAgreement(bool wasAccepted, int expectedUpdates)
        {
            var now = new DateTimeOffset(2026, 3, 10, 9, 0, 0, TimeSpan.Zero);
            var tenantId = Guid.NewGuid();
            var contract = ContractBuilder.Build().WithTenantId(tenantId).WithElectronicReceiptAcceptedAt(wasAccepted ? now.AddDays(-5) : null).Create();
            _dateTimeProviderMock.Setup(p => p.UtcNow).Returns(now);
            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contract.Id)).ReturnsAsync(contract);

            var response = await _contractService.AcceptTermsAsync(tenantId, contract.Id);

            response.IsSuccess.ShouldBeTrue();
            _contractRepositoryMock.Verify(r => r.AcceptElectronicReceiptAsync(contract.Id, now), Times.Exactly(expectedUpdates));
        }

        [Test]
        public async Task AcceptTermsAsync_ContractOfAnotherTenant_ReturnFailure()
        {
            var contract = SetupContract(tenantId: Guid.NewGuid());

            var response = await _contractService.AcceptTermsAsync(Guid.NewGuid(), contract.Id);

            response.Error.ShouldBe(ContractErrors.ContractDoesNotBelongToTenant);
            _contractRepositoryMock.Verify(r => r.AcceptElectronicReceiptAsync(It.IsAny<Guid>(), It.IsAny<DateTimeOffset>()), Times.Never);
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task DeleteContractByIdAsync_TransferReceived_ReturnContractHasBankTransfers(bool isFamilyAllowanceFund)
        {
            var contract = SetupContract(tenantId: Guid.NewGuid());
            SetupTransfer(contract, isFamilyAllowanceFund ? null : contract.Id, 200m);

            var response = await _contractService.DeleteContractByIdAsync(contract.Id);

            response.Error.ShouldBe(ContractErrors.ContractHasBankTransfers);
            _contractRepositoryMock.Verify(r => r.DeleteAsync(It.IsAny<Guid>()), Times.Never);
        }

        private void SetupTransfer(Contract contract, Guid? transferContractId, decimal amount)
        {
            var receivedAt = new DateTimeOffset(2026, 3, 3, 0, 0, 0, TimeSpan.Zero);
            var source = transferContractId.HasValue ? BankTransferSource.Tenant : BankTransferSource.FamilyAllowanceFund;
            _bankTransferRepositoryMock
                .Setup(r => r.GetByOwnerIdAsync(contract.OwnerId))
                .ReturnsAsync([new BankTransfer(contract.OwnerId, transferContractId, source, "ccsbtxn_1", amount, null, null, null, receivedAt, [new TransferAllocation(contract.Id, new RentPeriod(2026, 3), amount)])]);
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
            Guid id, Guid ownerId, Guid propertyId, string tenantEmail,
            decimal deposit, decimal familyAllowanceFundAmount, string note)
        {
            // Arrange
            decimal rent = 1000;
            decimal charges = 80;
            var startDate = new DateOnly(2026, 1, 15);
            DateOnly? endDate = startDate.AddYears(1);
            _guidProviderMock
                .Setup(p => p.NewGuid())
                .Returns(id);

            Contract? contractCreated = null;

            _contractRepositoryMock
                .Setup(r => r.AddAsync(It.IsAny<Contract>()))
                .Callback((Contract contract) => { contractCreated = contract; })
                .ReturnsAsync(() => contractCreated!);

            // Act
            await _contractService.CreateContractAsync(ownerId, propertyId, tenantEmail, rent, charges, deposit, familyAllowanceFundAmount, startDate, endDate, note);

            // Assert
            contractCreated.ShouldNotBeNull();
            contractCreated.Id.ShouldBe(id);
            contractCreated.OwnerId.ShouldBe(ownerId);
            contractCreated.PropertyId.ShouldBe(propertyId);
            contractCreated.TenantId.ShouldBeNull();
            contractCreated.TenantEmail.ShouldBe(tenantEmail);
            var initialRent = contractCreated.Rents.ShouldHaveSingleItem();
            initialRent.EffectiveFrom.ShouldBe(new RentPeriod(2026, 1));
            initialRent.Amount.ShouldBe(rent);
            initialRent.Charges.ShouldBe(charges);
            initialRent.FamilyAllowanceFundAmount.ShouldBe(familyAllowanceFundAmount);
            initialRent.Reason.ShouldBe(RentChangeReason.Initial);
            contractCreated.Deposit.ShouldBe(deposit);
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

            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(ownerId))
                .ReturnsAsync(owner);

            var response = await _contractService.GetTenantContractsAsync(tenantId);

            response.IsSuccess.ShouldBeTrue();
            var tenantContract = response.Value.ShouldHaveSingleItem();
            tenantContract.ContractId.ShouldBe(contract.Id);
            tenantContract.Rent.ShouldBe(contract.Rents[0].Amount);
            tenantContract.FamilyAllowanceFundAmount.ShouldBe(contract.Rents[0].FamilyAllowanceFundAmount);
            tenantContract.PropertyName.ShouldBe(property.Name);
            tenantContract.PropertyAddress.ShouldBe(property.Address);
            tenantContract.OwnerFullName.ShouldBe(owner.LandlordName);
            tenantContract.OwnerEmail.ShouldBe(owner.Email);
            tenantContract.OwnerAddress.ShouldBe(owner.OwnerProfile.Address);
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

            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(contract.OwnerId))
                .ReturnsAsync((User)null);

            var response = await _contractService.GetTenantContractsAsync(tenantId);

            response.IsSuccess.ShouldBeFalse();
            response.Error.ShouldBe(UserErrors.CouldNotFindUserWithId);
        }

        [Test]
        public async Task UpdateContractAsync_ContractExists_UpdateContract()
        {
            var contract = SetupContract(tenantId: Guid.NewGuid());
            var endDate = new DateOnly(2026, 6, 30);
            var updatedContract = ContractBuilder.Build().Create();

            _contractRepositoryMock
                .Setup(r => r.UpdateContractAsync(contract.Id, contract.TenantEmail, It.IsAny<List<Rent>>(), 800m, endDate, "note"))
                .ReturnsAsync(updatedContract);

            var response = await _contractService.UpdateContractAsync(contract.Id, contract.TenantEmail, 900m, 60m, 800m, 100m, null, endDate, "note");

            response.IsSuccess.ShouldBeTrue();
            response.Value.ShouldBe(updatedContract);
        }

        [Test, AutoData]
        public async Task UpdateContractAsync_ContractNotExist_ReturnFailure(Guid id)
        {
            _contractRepositoryMock
                .Setup(r => r.GetByIdAsync(id))
                .ReturnsAsync((Contract)null!);

            var response = await _contractService.UpdateContractAsync(id, "tenant@example.com", 900m, 60m, 800m, 0m, null, null, "note");

            response.Error.ShouldBe(ContractErrors.CouldNotFoundContractById);
        }

        [Test]
        public async Task UpdateContractAsync_EmailChangedWithoutTenant_UpdateContract()
        {
            var contract = SetupContract(tenantId: null);

            var response = await _contractService.UpdateContractAsync(contract.Id, "new@example.com", 900m, 60m, 800m, 0m, null, null, "note");

            response.IsSuccess.ShouldBeTrue();
            _contractRepositoryMock.Verify(r => r.UpdateContractAsync(contract.Id, "new@example.com", It.IsAny<List<Rent>>(), 800m, null, "note"), Times.Once);
        }

        [Test]
        public async Task UpdateContractAsync_EmailChangedWithTenant_ReturnTenantAlreadyAssigned()
        {
            var contract = SetupContract(tenantId: Guid.NewGuid());

            var response = await _contractService.UpdateContractAsync(contract.Id, "new@example.com", 900m, 60m, 800m, 0m, null, null, "note");

            response.Error.ShouldBe(ContractErrors.TenantAlreadyAssigned);
            VerifyContractNotUpdated();
        }

        [Test]
        public async Task UpdateContractAsync_EndDateBeforeStartDate_ReturnFailure()
        {
            var contract = SetupContract(tenantId: Guid.NewGuid());

            var response = await _contractService.UpdateContractAsync(contract.Id, contract.TenantEmail, 900m, 60m, 800m, 0m, null, contract.StartDate, "note");

            response.Error.ShouldBe(ContractErrors.EndDateBeforeStartDate);
            VerifyContractNotUpdated();
        }

        [Test]
        public async Task UpdateContractAsync_RentPaidAfterEndDate_ReturnFailure()
        {
            var contract = SetupContract(tenantId: Guid.NewGuid());
            SetupMarchRentPayment(contract);
            var endDate = new DateOnly(2026, 3, 30);

            var response = await _contractService.UpdateContractAsync(contract.Id, contract.TenantEmail, 900m, 60m, 800m, 0m, null, endDate, "note");

            response.Error.ShouldBe(ContractErrors.ContractHasRentPaymentsAfterEndDate);
            VerifyContractNotUpdated();
        }

        // The payment cannot be cancelled any more: it must not prevent the lease from ending
        [Test]
        public async Task UpdateContractAsync_RentPaidByTransferAfterEndDate_UpdateContract()
        {
            var contract = SetupContract(tenantId: Guid.NewGuid());
            SetupMarchRentPayment(contract);
            SetupTransfer(contract, contract.Id, 10000m);
            var endDate = new DateOnly(2026, 3, 30);

            await _contractService.UpdateContractAsync(contract.Id, contract.TenantEmail, 900m, 60m, 800m, 0m, null, endDate, "note");

            _contractRepositoryMock.Verify(r => r.UpdateContractAsync(contract.Id, contract.TenantEmail, It.IsAny<List<Rent>>(), 800m, endDate, "note"), Times.Once);
        }

        [Test]
        public async Task UpdateContractAsync_EndDateOnLastPaidDay_UpdateContract()
        {
            var contract = SetupContract(tenantId: Guid.NewGuid());
            SetupMarchRentPayment(contract);
            var endDate = new DateOnly(2026, 3, 31);

            var response = await _contractService.UpdateContractAsync(contract.Id, contract.TenantEmail, 900m, 60m, 800m, 0m, null, endDate, "note");

            response.IsSuccess.ShouldBeTrue();
        }

        [TestCase(null, 3)]
        [TestCase("2026-05", 5)]
        public async Task UpdateContractAsync_AmountsChanged_AddRentAndKeepThePreviousOne(string? applyFrom, int expectedMonth)
        {
            var contract = SetupContract(tenantId: Guid.NewGuid());
            var rentId = Guid.NewGuid();
            _guidProviderMock.Setup(p => p.NewGuid()).Returns(rentId);
            RentPeriod.TryParse(applyFrom, out var period);

            await _contractService.UpdateContractAsync(contract.Id, contract.TenantEmail, 900m, 60m, 800m, 100m, period, null, "note");

            List<Rent> expected = [contract.Rents[0], new Rent(rentId, new RentPeriod(2026, expectedMonth), 900m, 60m, 100m, RentChangeReason.Revision)];
            _contractRepositoryMock.Verify(r => r.UpdateContractAsync(
                contract.Id, contract.TenantEmail, It.Is<List<Rent>>(l => l.SequenceEqual(expected)), 800m, null, "note"), Times.Once);
        }

        [Test]
        public async Task UpdateContractAsync_AmountsNotChanged_KeepRentsAsIs()
        {
            var contract = SetupContract(tenantId: Guid.NewGuid());
            var rent = contract.Rents[0];

            await _contractService.UpdateContractAsync(contract.Id, contract.TenantEmail, rent.Amount, rent.Charges, 800m, rent.FamilyAllowanceFundAmount, null, null, "note");

            _contractRepositoryMock.Verify(r => r.UpdateContractAsync(
                contract.Id, contract.TenantEmail, It.Is<List<Rent>>(l => l.SequenceEqual(contract.Rents)), 800m, null, "note"), Times.Once);
        }

        [Test]
        public async Task CreateContractAsync_TenantEmailIsOwnerEmail_ReturnFailure()
        {
            var owner = OwnerBuilder.Build().Create();
            _userRepositoryMock.Setup(r => r.GetByIdAsync(owner.Id)).ReturnsAsync(owner);

            var response = await _contractService.CreateContractAsync(owner.Id, Guid.NewGuid(), owner.Email.ToUpperInvariant(), 900m, 60m, 800m, 0m, new DateOnly(2026, 1, 1), null, "note");

            response.Error.ShouldBe(ContractErrors.OwnerCannotBeTenant);
            _contractRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Contract>()), Times.Never);
        }

        [Test]
        public async Task UpdateContractAsync_TenantEmailIsOwnerEmail_ReturnFailure()
        {
            var contract = SetupContract(tenantId: null);
            var owner = OwnerBuilder.Build().WithId(contract.OwnerId).Create();
            _userRepositoryMock.Setup(r => r.GetByIdAsync(owner.Id)).ReturnsAsync(owner);

            var response = await _contractService.UpdateContractAsync(contract.Id, owner.Email, 900m, 60m, 800m, 0m, null, null, "note");

            response.Error.ShouldBe(ContractErrors.OwnerCannotBeTenant);
            VerifyContractNotUpdated();
        }

        private Contract SetupContract(Guid? tenantId)
        {
            var contract = ContractBuilder.Build()
                .WithTenantId(tenantId)
                .WithDates(new DateOnly(2026, 1, 1), null)
                .Create();

            _contractRepositoryMock
                .Setup(r => r.GetByIdAsync(contract.Id))
                .ReturnsAsync(contract);

            return contract;
        }

        private void SetupMarchRentPayment(Contract contract)
        {
            var rentPayment = new RentPayment(
                contract.Id, contract.OwnerId, contract.TenantId!.Value, contract.PropertyId, Guid.NewGuid(), new RentPeriod(2026, 3),
                new DateOnly(2026, 3, 1),
                new DateOnly(2026, 3, 31),
                800m, 50m, 0m, new DateTimeOffset(2026, 3, 3, 0, 0, 0, TimeSpan.Zero)
            );

            _rentPaymentRepositoryMock
                .Setup(r => r.GetByContractIdAsync(contract.Id))
                .ReturnsAsync([rentPayment]);
        }

        private void VerifyContractNotUpdated()
        {
            _contractRepositoryMock.Verify(r => r.UpdateContractAsync(
                It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<List<Rent>>(), It.IsAny<decimal>(), It.IsAny<DateOnly?>(), It.IsAny<string>()), Times.Never);
        }
    }
}
