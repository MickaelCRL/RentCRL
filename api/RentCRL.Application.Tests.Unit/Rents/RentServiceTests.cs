using Moq;
using RentCRL.Application.Rents;
using RentCRL.Domain.BankTransfers;
using RentCRL.Domain.Base;
using RentCRL.Domain.Contracts;
using RentCRL.Domain.Properties;
using RentCRL.Domain.RentPayments;
using RentCRL.Domain.Users;
using RentCRL.Tests.Utils;
using Shouldly;

namespace RentCRL.Application.Tests.Unit.Rents
{
    public class RentServiceTests
    {
        private static readonly DateTimeOffset Now = new(2026, 3, 10, 9, 0, 0, TimeSpan.Zero);
        private static readonly RentPeriod March = new(2026, 3);

        private Mock<IDateTimeProvider> _dateTimeProviderMock;
        private Mock<IContractRepository> _contractRepositoryMock;
        private Mock<IRentPaymentRepository> _rentPaymentRepositoryMock;
        private Mock<IPropertyRepository> _propertyRepositoryMock;
        private Mock<ITenantRepository> _tenantRepositoryMock;
        private Mock<IBankTransferRepository> _bankTransferRepositoryMock;
        private RentService _rentService;

        [SetUp]
        public void SetUp()
        {
            _dateTimeProviderMock = new Mock<IDateTimeProvider>();
            _contractRepositoryMock = new Mock<IContractRepository>();
            _rentPaymentRepositoryMock = new Mock<IRentPaymentRepository>();
            _propertyRepositoryMock = new Mock<IPropertyRepository>();
            _tenantRepositoryMock = new Mock<ITenantRepository>();
            _bankTransferRepositoryMock = new Mock<IBankTransferRepository>();

            _dateTimeProviderMock.Setup(p => p.UtcNow).Returns(Now);
            _rentPaymentRepositoryMock
                .Setup(r => r.AddIfNotExistsAsync(It.IsAny<RentPayment>()))
                .ReturnsAsync((RentPayment payment) => payment);

            _rentService = new RentService(
                _dateTimeProviderMock.Object,
                _contractRepositoryMock.Object,
                _rentPaymentRepositoryMock.Object,
                _propertyRepositoryMock.Object,
                _tenantRepositoryMock.Object,
                _bankTransferRepositoryMock.Object
            );
        }

        private static Contract ActiveContract(Guid ownerId) => ContractBuilder.Build()
            .WithOwnerId(ownerId)
            .WithTenantId(Guid.NewGuid())
            .WithRent(800m, 50m)
            .WithFamilyAllowanceFundAmount(200m)
            .WithDates(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero), null)
            .Create();

        [TestCase(BankTransferSource.Tenant, 300, RentStatus.Late)]
        [TestCase(BankTransferSource.Tenant, 650, RentStatus.WaitingForHousingAid)]
        [TestCase(BankTransferSource.FamilyAllowanceFund, 200, RentStatus.Late)]
        public async Task GetOwnerRentsAsync_TransferReceived_ReturnAmountOfEachPayer(BankTransferSource source, int amount, RentStatus expectedStatus)
        {
            var ownerId = Guid.NewGuid();
            var contract = ActiveContract(ownerId);
            _contractRepositoryMock.Setup(r => r.GetContractsByOwnerIdAsync(ownerId)).ReturnsAsync([contract]);
            _bankTransferRepositoryMock
                .Setup(r => r.GetByOwnerIdAsync(ownerId))
                .ReturnsAsync([new BankTransfer(ownerId, contract.Id, source, "ccsbtxn_1", amount, null, null, null, Now, [new TransferAllocation(contract.Id, "2026-03", amount)])]);

            var response = await _rentService.GetOwnerRentsAsync(ownerId, March);

            var line = response.Value.ShouldHaveSingleItem();
            line.ReceivedTenantAmount.ShouldBe(source == BankTransferSource.Tenant ? amount : 0);
            line.ReceivedHousingAid.ShouldBe(source == BankTransferSource.FamilyAllowanceFund ? amount : 0);
            line.Status.ShouldBe(expectedStatus);
        }

        #region RecordRentPaymentAsync

        [Test]
        public async Task RecordRentPaymentAsync_ValidRequest_CreatePaymentWithContractAmounts()
        {
            var ownerId = Guid.NewGuid();
            var contract = ActiveContract(ownerId);
            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contract.Id)).ReturnsAsync(contract);

            var paidAt = Now.AddDays(-5);
            var response = await _rentService.RecordRentPaymentAsync(ownerId, contract.Id, March, paidAt, null);

            response.IsSuccess.ShouldBeTrue();
            var payment = response.Value;
            payment.ContractId.ShouldBe(contract.Id);
            payment.TenantId.ShouldBe(contract.TenantId!.Value);
            payment.Period.ShouldBe("2026-03");
            payment.Rent.ShouldBe(800m);
            payment.Charges.ShouldBe(50m);
            payment.FamilyAllowanceFundAmount.ShouldBe(200m);
            payment.PaidAt.ShouldBe(paidAt);
        }

        [Test]
        public async Task RecordRentPaymentAsync_HousingAidProvided_UseProvidedAmount()
        {
            var ownerId = Guid.NewGuid();
            var contract = ActiveContract(ownerId);
            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contract.Id)).ReturnsAsync(contract);

            var response = await _rentService.RecordRentPaymentAsync(ownerId, contract.Id, March, Now, 180m);

            response.Value.FamilyAllowanceFundAmount.ShouldBe(180m);
        }

        [Test]
        public async Task RecordRentPaymentAsync_HousingAidAboveTotal_ReturnFailure()
        {
            var ownerId = Guid.NewGuid();
            var contract = ActiveContract(ownerId);
            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contract.Id)).ReturnsAsync(contract);

            var response = await _rentService.RecordRentPaymentAsync(ownerId, contract.Id, March, Now, 900m);

            response.Error.ShouldBe(RentPaymentErrors.InvalidFamilyAllowanceFundAmount);
        }

        [Test]
        public async Task RecordRentPaymentAsync_ContractOfAnotherOwner_ReturnFailure()
        {
            var contract = ActiveContract(Guid.NewGuid());
            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contract.Id)).ReturnsAsync(contract);

            var response = await _rentService.RecordRentPaymentAsync(Guid.NewGuid(), contract.Id, March, Now, null);

            response.Error.ShouldBe(ContractErrors.ContractDoesNotBelongToOwner);
            _rentPaymentRepositoryMock.Verify(r => r.AddAsync(It.IsAny<RentPayment>()), Times.Never);
        }

        [Test]
        public async Task RecordRentPaymentAsync_NoTenant_ReturnFailure()
        {
            var ownerId = Guid.NewGuid();
            var contract = ContractBuilder.Build().WithOwnerId(ownerId).WithTenantId(null).Create();
            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contract.Id)).ReturnsAsync(contract);

            var response = await _rentService.RecordRentPaymentAsync(ownerId, contract.Id, March, Now, null);

            response.Error.ShouldBe(RentPaymentErrors.ContractHasNoTenant);
        }

        [Test]
        public async Task RecordRentPaymentAsync_ContractNotActive_ReturnFailure()
        {
            var ownerId = Guid.NewGuid();
            var contract = ActiveContract(ownerId);
            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contract.Id)).ReturnsAsync(contract);

            var response = await _rentService.RecordRentPaymentAsync(ownerId, contract.Id, new RentPeriod(2024, 12), Now, null);

            response.Error.ShouldBe(RentPaymentErrors.ContractNotActiveForPeriod);
        }

        [Test]
        public async Task RecordRentPaymentAsync_PaidAtInFuture_ReturnFailure()
        {
            var ownerId = Guid.NewGuid();
            var contract = ActiveContract(ownerId);
            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contract.Id)).ReturnsAsync(contract);

            var response = await _rentService.RecordRentPaymentAsync(ownerId, contract.Id, March, Now.AddDays(2), null);

            response.Error.ShouldBe(RentPaymentErrors.PaidAtInFuture);
        }

        [Test]
        public async Task RecordRentPaymentAsync_AlreadyPaid_ReturnFailure()
        {
            var ownerId = Guid.NewGuid();
            var contract = ActiveContract(ownerId);
            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contract.Id)).ReturnsAsync(contract);

            var existing = await _rentService.RecordRentPaymentAsync(ownerId, contract.Id, March, Now, null);
            _rentPaymentRepositoryMock
                .Setup(r => r.GetByContractIdAndPeriodAsync(contract.Id, "2026-03"))
                .ReturnsAsync(existing.Value);

            var response = await _rentService.RecordRentPaymentAsync(ownerId, contract.Id, March, Now, null);

            response.Error.ShouldBe(RentPaymentErrors.RentAlreadyPaid);
        }

        [Test]
        public async Task RecordRentPaymentAsync_RecordedAtTheSameTime_ReturnAlreadyPaid()
        {
            var ownerId = Guid.NewGuid();
            var contract = ActiveContract(ownerId);
            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contract.Id)).ReturnsAsync(contract);
            _rentPaymentRepositoryMock.Setup(r => r.AddIfNotExistsAsync(It.IsAny<RentPayment>())).ReturnsAsync((RentPayment)null!);

            var response = await _rentService.RecordRentPaymentAsync(ownerId, contract.Id, March, Now, null);

            response.Error.ShouldBe(RentPaymentErrors.RentAlreadyPaid);
        }

        #endregion

        #region GetOwnerUnpaidRentsAsync

        [Test]
        public async Task GetOwnerUnpaidRentsAsync_ReturnUnpaidMonthsSinceTheLeaseWasCreated()
        {
            var ownerId = Guid.NewGuid();
            var contract = ContractBuilder.Build()
                .WithOwnerId(ownerId)
                .WithTenantId(Guid.NewGuid())
                .WithRent(800m, 50m)
                .WithDates(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero), null)
                .WithCreated(new DateTimeOffset(2025, 12, 20, 0, 0, 0, TimeSpan.Zero))
                .Create();
            var pendingInvitation = ContractBuilder.Build().WithOwnerId(ownerId).WithTenantId(null).Create();
            var payment = new RentPayment(
                contract.Id, ownerId, contract.TenantId!.Value, contract.PropertyId, "2026-01",
                new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 1, 31, 0, 0, 0, TimeSpan.Zero),
                800m, 50m, 0m, Now
            );
            _contractRepositoryMock.Setup(r => r.GetContractsByOwnerIdAsync(ownerId)).ReturnsAsync([contract, pendingInvitation]);
            _rentPaymentRepositoryMock.Setup(r => r.GetByOwnerIdAsync(ownerId)).ReturnsAsync([payment]);

            var response = await _rentService.GetOwnerUnpaidRentsAsync(ownerId);

            response.Value.Select(l => (l.Period, l.Status)).ShouldBe([
                ("2025-12", RentStatus.Late),
                ("2026-02", RentStatus.Late),
                ("2026-03", RentStatus.Late),
                ("2026-04", RentStatus.Pending)
            ]);
        }

        #endregion

        #region GetOwnerRentsAsync

        [Test]
        public async Task GetOwnerRentsAsync_PaidAndUnpaidContracts_ReturnLinesWithStatus()
        {
            var ownerId = Guid.NewGuid();
            var paidContract = ActiveContract(ownerId);
            var lateContract = ActiveContract(ownerId);
            var pendingInvitation = ContractBuilder.Build().WithOwnerId(ownerId).WithTenantId(null).Create();

            _contractRepositoryMock
                .Setup(r => r.GetContractsByOwnerIdAsync(ownerId))
                .ReturnsAsync([paidContract, lateContract, pendingInvitation]);

            _contractRepositoryMock.Setup(r => r.GetByIdAsync(paidContract.Id)).ReturnsAsync(paidContract);
            var payment = (await _rentService.RecordRentPaymentAsync(ownerId, paidContract.Id, March, Now, 150m)).Value;

            _rentPaymentRepositoryMock
                .Setup(r => r.GetByOwnerIdAndPeriodAsync(ownerId, "2026-03"))
                .ReturnsAsync([payment]);
            _propertyRepositoryMock
                .Setup(r => r.GetPropertiesByOwnerIdAsync(ownerId))
                .ReturnsAsync(new List<Property>());
            _tenantRepositoryMock
                .Setup(r => r.GetByIdsAsync(It.IsAny<List<Guid>>()))
                .ReturnsAsync(new List<Tenant>());

            var response = await _rentService.GetOwnerRentsAsync(ownerId, March);

            response.IsSuccess.ShouldBeTrue();
            response.Value.Count.ShouldBe(2);

            var paidLine = response.Value.Single(l => l.ContractId == paidContract.Id);
            paidLine.Status.ShouldBe(RentStatus.Paid);
            paidLine.RentPaymentId.ShouldBe(payment.Id);
            paidLine.FamilyAllowanceFundAmount.ShouldBe(150m);

            var lateLine = response.Value.Single(l => l.ContractId == lateContract.Id);
            lateLine.Status.ShouldBe(RentStatus.Late);
            lateLine.RentPaymentId.ShouldBeNull();
            lateLine.Total.ShouldBe(850m);
        }

        [Test]
        public async Task GetOwnerRentsAsync_NoActiveContract_ReturnEmptyList()
        {
            var ownerId = Guid.NewGuid();
            _contractRepositoryMock
                .Setup(r => r.GetContractsByOwnerIdAsync(ownerId))
                .ReturnsAsync(new List<Contract>());

            var response = await _rentService.GetOwnerRentsAsync(ownerId, March);

            response.IsSuccess.ShouldBeTrue();
            response.Value.ShouldBeEmpty();
        }

        #endregion

        #region DeleteRentPaymentAsync

        [Test]
        public async Task DeleteRentPaymentAsync_PaymentOfAnotherOwner_ReturnFailure()
        {
            var ownerId = Guid.NewGuid();
            var contract = ActiveContract(ownerId);
            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contract.Id)).ReturnsAsync(contract);
            var payment = (await _rentService.RecordRentPaymentAsync(ownerId, contract.Id, March, Now, null)).Value;
            _rentPaymentRepositoryMock.Setup(r => r.GetByIdAsync(payment.Id)).ReturnsAsync(payment);

            var response = await _rentService.DeleteRentPaymentAsync(Guid.NewGuid(), payment.Id);

            response.Error.ShouldBe(RentPaymentErrors.RentPaymentDoesNotBelongToUser);
            _rentPaymentRepositoryMock.Verify(r => r.DeleteAsync(payment.Id), Times.Never);
        }

        [Test]
        public async Task DeleteRentPaymentAsync_OwnPayment_DeletePayment()
        {
            var ownerId = Guid.NewGuid();
            var contract = ActiveContract(ownerId);
            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contract.Id)).ReturnsAsync(contract);
            var payment = (await _rentService.RecordRentPaymentAsync(ownerId, contract.Id, March, Now, null)).Value;
            _rentPaymentRepositoryMock.Setup(r => r.GetByIdAsync(payment.Id)).ReturnsAsync(payment);

            var response = await _rentService.DeleteRentPaymentAsync(ownerId, payment.Id);

            response.IsSuccess.ShouldBeTrue();
            _rentPaymentRepositoryMock.Verify(r => r.DeleteAsync(payment.Id), Times.Once);
        }

        [TestCase(true, 0, "ReceiptAlreadyDelivered")]
        [TestCase(false, 850, "RentPaidByBankTransfer")]
        [TestCase(false, 300, null)]
        public async Task DeleteRentPaymentAsync_FinalPayment_ReturnFailure(bool isReceiptDelivered, int transferred, string? expectedError)
        {
            var ownerId = Guid.NewGuid();
            var contract = ActiveContract(ownerId);
            var payment = new RentPayment(
                Guid.NewGuid(), contract.Id, ownerId, contract.TenantId!.Value, contract.PropertyId, "2026-03",
                new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 3, 31, 0, 0, 0, TimeSpan.Zero),
                800m, 50m, 0m, Now, null, null, isReceiptDelivered ? Now : null
            );
            _contractRepositoryMock.Setup(r => r.GetContractsByOwnerIdAsync(ownerId)).ReturnsAsync([contract]);
            _rentPaymentRepositoryMock.Setup(r => r.GetByIdAsync(payment.Id)).ReturnsAsync(payment);
            _rentPaymentRepositoryMock.Setup(r => r.GetByOwnerIdAndPeriodAsync(ownerId, "2026-03")).ReturnsAsync([payment]);
            if (transferred > 0)
                _bankTransferRepositoryMock
                    .Setup(r => r.GetByOwnerIdAsync(ownerId))
                    .ReturnsAsync([new BankTransfer(ownerId, contract.Id, BankTransferSource.Tenant, "ccsbtxn_1", transferred, null, null, null, Now, [new TransferAllocation(contract.Id, "2026-03", transferred)])]);

            var line = (await _rentService.GetOwnerRentsAsync(ownerId, March)).Value.ShouldHaveSingleItem();
            var response = await _rentService.DeleteRentPaymentAsync(ownerId, payment.Id);

            line.CanBeCancelled.ShouldBe(expectedError == null);
            response.IsSuccess.ShouldBe(expectedError == null);
            if (expectedError != null)
                response.Error.Code.ShouldBe(expectedError);
            _rentPaymentRepositoryMock.Verify(r => r.DeleteAsync(payment.Id), expectedError == null ? Times.Once() : Times.Never());
        }

        #endregion
    }
}
