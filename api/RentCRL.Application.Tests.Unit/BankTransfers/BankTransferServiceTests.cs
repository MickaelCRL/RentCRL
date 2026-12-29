using Moq;
using RentCRL.Application.BankTransfers;
using RentCRL.Application.PaymentAccounts;
using RentCRL.Application.Rents;
using RentCRL.Domain.BankTransfers;
using RentCRL.Domain.Contracts;
using RentCRL.Domain.PaymentAccounts;
using RentCRL.Domain.Properties;
using RentCRL.Domain.RentPayments;
using RentCRL.Domain.Results;
using RentCRL.Domain.Users;
using RentCRL.Tests.Utils;
using Shouldly;

namespace RentCRL.Application.Tests.Unit.BankTransfers
{
    // Rent 800 + charges 50, housing aid 200: the tenant pays 650
    public class BankTransferServiceTests
    {
        private const string Payload = "{}";
        private const string Signature = "signature";
        private const string AccountId = "acct_123";
        private const string TenantCustomer = "cus_tenant";
        private const string CafCustomer = "cus_caf";
        private static readonly DateTimeOffset IbanCreatedAt = new(2026, 1, 10, 0, 0, 0, TimeSpan.Zero);
        private static readonly RentPeriod February = new(2026, 2);

        private Mock<IPaymentAccountProvider> _paymentAccountProviderMock;
        private Mock<IPaymentAccountService> _paymentAccountServiceMock;
        private Mock<IRentService> _rentServiceMock;
        private Mock<IReceiptService> _receiptServiceMock;
        private Mock<IBankTransferRepository> _bankTransferRepositoryMock;
        private Mock<IOwnerRepository> _ownerRepositoryMock;
        private Mock<IContractRepository> _contractRepositoryMock;
        private Mock<ITenantRepository> _tenantRepositoryMock;
        private Mock<IRentPaymentRepository> _rentPaymentRepositoryMock;
        private BankTransferService _bankTransferService;
        private Owner _owner;
        private Contract _contract;
        private List<BankTransfer> _storedTransfers;

        [SetUp]
        public void Setup()
        {
            _paymentAccountProviderMock = new Mock<IPaymentAccountProvider>();
            _paymentAccountServiceMock = new Mock<IPaymentAccountService>();
            _rentServiceMock = new Mock<IRentService>();
            _receiptServiceMock = new Mock<IReceiptService>();
            _bankTransferRepositoryMock = new Mock<IBankTransferRepository>();
            _ownerRepositoryMock = new Mock<IOwnerRepository>();
            _contractRepositoryMock = new Mock<IContractRepository>();
            _tenantRepositoryMock = new Mock<ITenantRepository>();
            _rentPaymentRepositoryMock = new Mock<IRentPaymentRepository>();

            var tenant = TenantBuilder.Build().WithLastName("Durand").Create();
            _tenantRepositoryMock.Setup(r => r.GetByIdsAsync(It.IsAny<List<Guid>>())).ReturnsAsync([tenant]);

            _owner = OwnerBuilder.Build().WithPaymentAccountId(AccountId).WithFamilyAllowanceFundIban(CafCustomer, IbanCreatedAt).Create();
            _contract = ContractBuilder.Build()
                .WithOwnerId(_owner.Id)
                .WithTenantId(tenant.Id)
                .WithRent(800m, 50m)
                .WithFamilyAllowanceFundAmount(200m)
                .WithDates(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero), null)
                .WithVirtualIban(TenantCustomer, IbanCreatedAt)
                .Create();
            _storedTransfers = [];

            _ownerRepositoryMock.Setup(r => r.GetByPaymentAccountIdAsync(AccountId)).ReturnsAsync(_owner);
            _contractRepositoryMock.Setup(r => r.GetContractsByOwnerIdAsync(_owner.Id)).ReturnsAsync([_contract]);
            _bankTransferRepositoryMock.Setup(r => r.GetByOwnerIdAsync(_owner.Id)).ReturnsAsync(() => _storedTransfers.ToList());
            _bankTransferRepositoryMock
                .Setup(r => r.AddIfNotExistsAsync(It.IsAny<BankTransfer>()))
                .Callback((BankTransfer transfer) => _storedTransfers.Add(transfer))
                .ReturnsAsync((BankTransfer transfer) => transfer);
            _paymentAccountProviderMock
                .Setup(p => p.CollectTransferAsync(AccountId, It.IsAny<ReceivedTransfer>()))
                .ReturnsAsync(Result.Success());
            _rentServiceMock
                .Setup(s => s.RecordRentPaymentAsync(_owner.Id, _contract.Id, February, It.IsAny<DateTimeOffset>(), It.IsAny<decimal?>()))
                .ReturnsAsync((Guid ownerId, Guid contractId, RentPeriod period, DateTimeOffset paidAt, decimal? housingAid) => new RentPayment(
                    contractId, ownerId, _contract.TenantId!.Value, _contract.PropertyId, period.ToString(),
                    new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 2, 28, 0, 0, 0, TimeSpan.Zero),
                    800m, 50m, housingAid!.Value, paidAt));

            _bankTransferService = new BankTransferService(
                _paymentAccountProviderMock.Object,
                _paymentAccountServiceMock.Object,
                _rentServiceMock.Object,
                _receiptServiceMock.Object,
                _bankTransferRepositoryMock.Object,
                _ownerRepositoryMock.Object,
                _contractRepositoryMock.Object,
                new Mock<IPropertyRepository>().Object,
                _tenantRepositoryMock.Object,
                _rentPaymentRepositoryMock.Object
            );
        }

        private Task<Result> ReceiveAsync(string customerId, decimal amount, int month, int day, string transactionId = null)
        {
            var id = transactionId ?? Guid.NewGuid().ToString();
            _paymentAccountProviderMock
                .Setup(p => p.ReadNotification(Payload, Signature))
                .Returns(new PaymentNotification(PaymentNotificationType.TransferReceived, AccountId, customerId, id));
            _paymentAccountProviderMock
                .Setup(p => p.GetTransferAsync(AccountId, customerId, id))
                .ReturnsAsync(new ReceivedTransfer(id, customerId, amount, "LOYER DURAND", "Paul Durand", "1234", new DateTimeOffset(2026, month, day, 9, 0, 0, TimeSpan.Zero)));

            return _bankTransferService.HandleNotificationAsync(Payload, Signature);
        }

        private void VerifyRecorded(decimal housingAid, Times times)
        {
            _rentServiceMock.Verify(s => s.RecordRentPaymentAsync(_owner.Id, _contract.Id, February, It.IsAny<DateTimeOffset>(), housingAid), times);
        }

        private void VerifyNothingRecorded()
        {
            _rentServiceMock.Verify(s => s.RecordRentPaymentAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<RentPeriod>(), It.IsAny<DateTimeOffset>(), It.IsAny<decimal?>()), Times.Never);
        }

        [Test]
        public async Task HandleNotificationAsync_InvalidSignature_ReturnFailureWithoutReadingAnything()
        {
            _paymentAccountProviderMock
                .Setup(p => p.ReadNotification(Payload, Signature))
                .Returns(PaymentAccountErrors.InvalidNotification);

            var response = await _bankTransferService.HandleNotificationAsync(Payload, Signature);

            response.Error.ShouldBe(PaymentAccountErrors.InvalidNotification);
            _ownerRepositoryMock.VerifyNoOtherCalls();
        }

        [Test]
        public async Task HandleNotificationAsync_AccountUpdated_IssueIbans()
        {
            _paymentAccountProviderMock
                .Setup(p => p.ReadNotification(Payload, Signature))
                .Returns(new PaymentNotification(PaymentNotificationType.AccountUpdated, AccountId));
            _paymentAccountServiceMock.Setup(s => s.IssueVirtualIbansAsync(_owner.Id)).ReturnsAsync(Result.Success());

            var response = await _bankTransferService.HandleNotificationAsync(Payload, Signature);

            response.IsSuccess.ShouldBeTrue();
            _paymentAccountServiceMock.Verify(s => s.IssueVirtualIbansAsync(_owner.Id), Times.Once);
        }

        [Test]
        public async Task HandleNotificationAsync_WholeRent_RecordRentSendReceiptAndCollect()
        {
            var response = await ReceiveAsync(TenantCustomer, 850m, 2, 3);

            response.IsSuccess.ShouldBeTrue();
            VerifyRecorded(0m, Times.Once());
            _receiptServiceMock.Verify(s => s.SendReceiptAsync(_owner.Id, It.IsAny<Guid>()), Times.Once);
            _paymentAccountProviderMock.Verify(p => p.CollectTransferAsync(AccountId, It.IsAny<ReceivedTransfer>()), Times.Once);
        }

        [Test]
        public async Task HandleNotificationAsync_TenantShareThenHousingAid_RecordRentWhenBothReceived()
        {
            await ReceiveAsync(TenantCustomer, 650m, 2, 3);
            VerifyNothingRecorded();

            await ReceiveAsync(CafCustomer, 200m, 3, 5);
            VerifyRecorded(200m, Times.Once());
            _receiptServiceMock.Verify(s => s.SendReceiptAsync(_owner.Id, It.IsAny<Guid>()), Times.Once);
        }

        [Test]
        public async Task HandleNotificationAsync_HousingAidThenTenantShare_RecordRentWhenTenantPays()
        {
            await ReceiveAsync(CafCustomer, 200m, 3, 5);
            VerifyNothingRecorded();
            _receiptServiceMock.Verify(s => s.SendReceiptAsync(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);

            await ReceiveAsync(TenantCustomer, 650m, 3, 6);
            VerifyRecorded(200m, Times.Once());
            _receiptServiceMock.Verify(s => s.SendReceiptAsync(_owner.Id, It.IsAny<Guid>()), Times.Once);
        }

        [Test]
        public async Task HandleNotificationAsync_UnexpectedAmount_KeepForReviewButCollect()
        {
            await ReceiveAsync(TenantCustomer, 700m, 2, 3);

            _storedTransfers.ShouldHaveSingleItem().NeedsReview.ShouldBeTrue();
            VerifyNothingRecorded();
            _paymentAccountProviderMock.Verify(p => p.CollectTransferAsync(AccountId, It.IsAny<ReceivedTransfer>()), Times.Once);
        }

        [Test]
        public async Task HandleNotificationAsync_SameNotificationTwice_StoreOnce()
        {
            await ReceiveAsync(TenantCustomer, 300m, 2, 3, "ccsbtxn_1");
            await ReceiveAsync(TenantCustomer, 300m, 2, 3, "ccsbtxn_1");

            _storedTransfers.ShouldHaveSingleItem();
            VerifyNothingRecorded();
        }

        [Test]
        public async Task HandleNotificationAsync_RentAlreadyRecorded_DoNotSendReceipt()
        {
            _rentServiceMock
                .Setup(s => s.RecordRentPaymentAsync(_owner.Id, _contract.Id, February, It.IsAny<DateTimeOffset>(), It.IsAny<decimal?>()))
                .ReturnsAsync(RentPaymentErrors.RentAlreadyPaid);

            var response = await ReceiveAsync(TenantCustomer, 850m, 2, 3);

            response.IsSuccess.ShouldBeTrue();
            _receiptServiceMock.Verify(s => s.SendReceiptAsync(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
        }

        [Test]
        public async Task HandleNotificationAsync_CollectFails_ReturnFailureSoTheProviderRetries()
        {
            _paymentAccountProviderMock
                .Setup(p => p.CollectTransferAsync(AccountId, It.IsAny<ReceivedTransfer>()))
                .ReturnsAsync(Result.Failure(PaymentAccountErrors.PaymentProviderUnavailable));

            var response = await ReceiveAsync(TenantCustomer, 850m, 2, 3);

            response.Error.ShouldBe(PaymentAccountErrors.PaymentProviderUnavailable);
        }

        private async Task<BankTransfer> ReceiveUnclearTransferAsync(decimal amount)
        {
            await ReceiveAsync(TenantCustomer, amount, 2, 3);
            var transfer = _storedTransfers.Single();
            transfer.NeedsReview.ShouldBeTrue();

            _bankTransferRepositoryMock.Setup(r => r.GetByIdAsync(transfer.Id)).ReturnsAsync(transfer);
            _bankTransferRepositoryMock
                .Setup(r => r.AllocateAsync(transfer.Id, It.IsAny<List<TransferAllocation>>()))
                .Callback((Guid _, List<TransferAllocation> allocations) => _storedTransfers = [new BankTransfer(
                    transfer.OwnerId, transfer.ContractId, transfer.Source, transfer.TransactionId, transfer.Amount,
                    transfer.Reference, transfer.SenderName, transfer.SenderIbanLast4, transfer.ReceivedAt, allocations)]);
            return transfer;
        }

        [Test]
        public async Task AllocateTransferAsync_WholeRentReceived_RecordRentAndSendReceipt()
        {
            var transfer = await ReceiveUnclearTransferAsync(900m);

            var response = await _bankTransferService.AllocateTransferAsync(_owner.Id, transfer.Id, [new SelectedRent(_contract.Id, February)]);

            response.IsSuccess.ShouldBeTrue();
            _storedTransfers.Single().UnallocatedAmount.ShouldBe(50m);
            VerifyRecorded(0m, Times.Once());
            _receiptServiceMock.Verify(s => s.SendReceiptAsync(_owner.Id, It.IsAny<Guid>()), Times.Once);
        }

        [Test]
        public async Task AllocateTransferAsync_HousingAidMissing_WaitForIt()
        {
            var transfer = await ReceiveUnclearTransferAsync(700m);

            var response = await _bankTransferService.AllocateTransferAsync(_owner.Id, transfer.Id, [new SelectedRent(_contract.Id, February)]);

            response.IsSuccess.ShouldBeTrue();
            _storedTransfers.Single().NeedsReview.ShouldBeFalse();
            VerifyNothingRecorded();
        }

        [Test]
        public async Task AllocateTransferAsync_RentOfAnotherLease_ReturnFailure()
        {
            var transfer = await ReceiveUnclearTransferAsync(700m);

            var response = await _bankTransferService.AllocateTransferAsync(_owner.Id, transfer.Id, [new SelectedRent(Guid.NewGuid(), February)]);

            response.Error.ShouldBe(BankTransferErrors.SelectedRentNotPayable);
        }

        [Test]
        public async Task AllocateTransferAsync_RentAlreadyPaid_ReturnFailure()
        {
            var transfer = await ReceiveUnclearTransferAsync(700m);
            _rentPaymentRepositoryMock
                .Setup(r => r.GetByContractIdAndPeriodAsync(_contract.Id, "2026-02"))
                .ReturnsAsync(new RentPayment(
                    _contract.Id, _owner.Id, _contract.TenantId!.Value, _contract.PropertyId, "2026-02",
                    new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 2, 28, 0, 0, 0, TimeSpan.Zero),
                    800m, 50m, 0m, IbanCreatedAt));

            var response = await _bankTransferService.AllocateTransferAsync(_owner.Id, transfer.Id, [new SelectedRent(_contract.Id, February)]);

            response.Error.ShouldBe(RentPaymentErrors.RentAlreadyPaid);
            _bankTransferRepositoryMock.Verify(r => r.AllocateAsync(It.IsAny<Guid>(), It.IsAny<List<TransferAllocation>>()), Times.Never);
        }

        [Test]
        public async Task AllocateTransferAsync_TransferOfAnotherOwner_ReturnFailure()
        {
            var transfer = await ReceiveUnclearTransferAsync(700m);

            var response = await _bankTransferService.AllocateTransferAsync(Guid.NewGuid(), transfer.Id, [new SelectedRent(_contract.Id, February)]);

            response.Error.ShouldBe(BankTransferErrors.BankTransferDoesNotBelongToOwner);
        }

        [Test]
        public async Task MarkAsReviewedAsync_TransferOfAnotherOwner_ReturnFailure()
        {
            await ReceiveAsync(TenantCustomer, 700m, 2, 3);
            var transfer = _storedTransfers.Single();
            _bankTransferRepositoryMock.Setup(r => r.GetByIdAsync(transfer.Id)).ReturnsAsync(transfer);

            var response = await _bankTransferService.MarkAsReviewedAsync(Guid.NewGuid(), transfer.Id);

            response.Error.ShouldBe(BankTransferErrors.BankTransferDoesNotBelongToOwner);
            _bankTransferRepositoryMock.Verify(r => r.MarkAsReviewedAsync(It.IsAny<Guid>()), Times.Never);
        }
    }
}
