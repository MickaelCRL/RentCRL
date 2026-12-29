using Moq;
using RentCRL.Application.Rents;
using RentCRL.Domain.Base;
using RentCRL.Domain.Contracts;
using RentCRL.Domain.Emails;
using RentCRL.Domain.Properties;
using RentCRL.Domain.RentPayments;
using RentCRL.Domain.Results;
using RentCRL.Domain.Users;
using RentCRL.Tests.Utils;
using Shouldly;

namespace RentCRL.Application.Tests.Unit.Rents
{
    public class ReceiptServiceTests
    {
        private static readonly DateTimeOffset Now = new(2026, 3, 10, 9, 0, 0, TimeSpan.Zero);

        private Mock<IDateTimeProvider> _dateTimeProviderMock;
        private Mock<IRentPaymentRepository> _rentPaymentRepositoryMock;
        private Mock<IOwnerRepository> _ownerRepositoryMock;
        private Mock<ITenantRepository> _tenantRepositoryMock;
        private Mock<IPropertyRepository> _propertyRepositoryMock;
        private Mock<IContractRepository> _contractRepositoryMock;
        private Mock<IReceiptGenerator> _receiptGeneratorMock;
        private Mock<IEmailService> _emailServiceMock;
        private ReceiptService _receiptService;

        private Owner _owner;
        private Tenant _tenant;
        private Property _property;
        private RentPayment _rentPayment;

        [SetUp]
        public void SetUp()
        {
            _dateTimeProviderMock = new Mock<IDateTimeProvider>();
            _rentPaymentRepositoryMock = new Mock<IRentPaymentRepository>();
            _ownerRepositoryMock = new Mock<IOwnerRepository>();
            _tenantRepositoryMock = new Mock<ITenantRepository>();
            _propertyRepositoryMock = new Mock<IPropertyRepository>();
            _contractRepositoryMock = new Mock<IContractRepository>();
            _receiptGeneratorMock = new Mock<IReceiptGenerator>();
            _emailServiceMock = new Mock<IEmailService>();

            _owner = OwnerBuilder.Build().Create();
            _tenant = TenantBuilder.Build().Create();
            _property = PropertyBuilder.Build().WithOwnerId(_owner.Id).Create();
            _rentPayment = new RentPayment(
                Guid.NewGuid(), Guid.NewGuid(), _owner.Id, _tenant.Id, _property.Id, "2026-03",
                new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 3, 31, 0, 0, 0, TimeSpan.Zero),
                800m, 50m, 200m, Now
            );

            _dateTimeProviderMock.Setup(p => p.UtcNow).Returns(Now);
            SetupContract(electronicReceiptAcceptedAt: Now);
            _rentPaymentRepositoryMock.Setup(r => r.GetByIdAsync(_rentPayment.Id)).ReturnsAsync(_rentPayment);
            _ownerRepositoryMock.Setup(r => r.GetByIdAsync(_owner.Id)).ReturnsAsync(_owner);
            _tenantRepositoryMock.Setup(r => r.GetByIdAsync(_tenant.Id)).ReturnsAsync(_tenant);
            _propertyRepositoryMock.Setup(r => r.GetByIdAsync(_property.Id)).ReturnsAsync(_property);
            _receiptGeneratorMock.Setup(g => g.GenerateReceipt(It.IsAny<RentReceipt>())).Returns([1, 2, 3]);
            _emailServiceMock.Setup(s => s.SendEmailAsync(It.IsAny<EmailMessage>())).ReturnsAsync(Result.Success());

            _receiptService = new ReceiptService(
                _dateTimeProviderMock.Object,
                _rentPaymentRepositoryMock.Object,
                _ownerRepositoryMock.Object,
                _tenantRepositoryMock.Object,
                _propertyRepositoryMock.Object,
                _contractRepositoryMock.Object,
                _receiptGeneratorMock.Object,
                _emailServiceMock.Object
            );
        }

        [Test]
        public async Task GetOwnerReceiptAsync_OwnPayment_ReturnPdfWithReceiptData()
        {
            RentReceipt receipt = null;
            _receiptGeneratorMock
                .Setup(g => g.GenerateReceipt(It.IsAny<RentReceipt>()))
                .Callback((RentReceipt r) => receipt = r)
                .Returns([1, 2, 3]);

            var response = await _receiptService.GetOwnerReceiptAsync(_owner.Id, _rentPayment.Id);

            response.IsSuccess.ShouldBeTrue();
            response.Value.FileName.ShouldBe("quittance-loyer-2026-03.pdf");
            response.Value.Content.ShouldBe(new byte[] { 1, 2, 3 });

            receipt.ShouldNotBeNull();
            receipt.OwnerFullName.ShouldBe($"{_owner.FirstName} {_owner.LastName}");
            receipt.OwnerRepresentativeName.ShouldBeNull();
            receipt.TenantFullName.ShouldBe($"{_tenant.FirstName} {_tenant.LastName}");
            receipt.PropertyAddress.ShouldBe(_property.Address);
            receipt.Total.ShouldBe(850m);
            receipt.TenantAmount.ShouldBe(650m);
            receipt.IssuedAt.ShouldBe(new DateOnly(2026, 3, 10));
        }

        [Test]
        public async Task GetOwnerReceiptAsync_OwnerIsCompany_ReceiptIssuedByCompany()
        {
            var company = OwnerBuilder.Build().WithCompany("SCI Les Lilas", "123456789").Create();
            _ownerRepositoryMock
                .Setup(r => r.GetByIdAsync(_owner.Id))
                .ReturnsAsync(company);

            RentReceipt receipt = null;
            _receiptGeneratorMock
                .Setup(g => g.GenerateReceipt(It.IsAny<RentReceipt>()))
                .Callback((RentReceipt r) => receipt = r)
                .Returns([1]);

            await _receiptService.GetOwnerReceiptAsync(_owner.Id, _rentPayment.Id);

            receipt.OwnerFullName.ShouldBe("SCI Les Lilas");
            receipt.OwnerRepresentativeName.ShouldBe($"{company.FirstName} {company.LastName}");
            receipt.OwnerSiren.ShouldBe("123456789");
            receipt.OwnerTradeRegisterCity.ShouldBe("Lyon");
        }

        [Test]
        public async Task GetOwnerReceiptAsync_PaymentOfAnotherOwner_ReturnFailure()
        {
            var response = await _receiptService.GetOwnerReceiptAsync(Guid.NewGuid(), _rentPayment.Id);

            response.Error.ShouldBe(RentPaymentErrors.RentPaymentDoesNotBelongToUser);
            _receiptGeneratorMock.Verify(g => g.GenerateReceipt(It.IsAny<RentReceipt>()), Times.Never);
        }

        [Test]
        public async Task GetTenantReceiptAsync_PaymentOfAnotherTenant_ReturnFailure()
        {
            var response = await _receiptService.GetTenantReceiptAsync(Guid.NewGuid(), _rentPayment.Id);

            response.Error.ShouldBe(RentPaymentErrors.RentPaymentDoesNotBelongToUser);
        }

        [Test]
        public async Task GetTenantReceiptAsync_UnknownPayment_ReturnFailure()
        {
            var response = await _receiptService.GetTenantReceiptAsync(_tenant.Id, Guid.NewGuid());

            response.Error.ShouldBe(RentPaymentErrors.CouldNotFoundRentPaymentById);
        }

        [Test]
        public async Task SendReceiptAsync_OwnPayment_SendEmailWithPdfToTenant()
        {
            EmailMessage message = null;
            _emailServiceMock
                .Setup(s => s.SendEmailAsync(It.IsAny<EmailMessage>()))
                .Callback((EmailMessage m) => message = m)
                .ReturnsAsync(Result.Success());

            var response = await _receiptService.SendReceiptAsync(_owner.Id, _rentPayment.Id);

            response.IsSuccess.ShouldBeTrue();
            message.ShouldNotBeNull();
            message.ToEmail.ShouldBe(_tenant.Email);
            message.Subject.ShouldContain("mars 2026");
            var attachment = message.Attachments.ShouldHaveSingleItem();
            attachment.Name.ShouldBe("quittance-loyer-2026-03.pdf");
            _rentPaymentRepositoryMock.Verify(r => r.MarkReceiptAsDeliveredAsync(_rentPayment.Id, Now), Times.Once);
            _rentPaymentRepositoryMock.Verify(r => r.MarkReceiptAsEmailedAsync(_rentPayment.Id, Now), Times.Once);
        }

        private void SetupContract(DateTimeOffset? electronicReceiptAcceptedAt)
        {
            var contract = ContractBuilder.Build().WithId(_rentPayment.ContractId).WithElectronicReceiptAcceptedAt(electronicReceiptAcceptedAt).Create();
            _contractRepositoryMock.Setup(r => r.GetByIdAsync(contract.Id)).ReturnsAsync(contract);
        }

        [Test]
        public async Task SendReceiptAsync_ElectronicReceiptNotAccepted_DoNotSendEmail()
        {
            SetupContract(electronicReceiptAcceptedAt: null);

            var response = await _receiptService.SendReceiptAsync(_owner.Id, _rentPayment.Id);

            response.Error.ShouldBe(RentPaymentErrors.ElectronicReceiptNotAccepted);
            _emailServiceMock.Verify(s => s.SendEmailAsync(It.IsAny<EmailMessage>()), Times.Never);
        }

        [Test]
        public async Task SendReceiptAsync_EmailNotSent_ReceiptIsNotDelivered()
        {
            _emailServiceMock
                .Setup(s => s.SendEmailAsync(It.IsAny<EmailMessage>()))
                .ReturnsAsync(Result.Failure(new Error("EmailNotSent", "Email could not be sent.")));

            var response = await _receiptService.SendReceiptAsync(_owner.Id, _rentPayment.Id);

            response.IsSuccess.ShouldBeFalse();
            _rentPaymentRepositoryMock.Verify(r => r.MarkReceiptAsDeliveredAsync(It.IsAny<Guid>(), It.IsAny<DateTimeOffset>()), Times.Never);
            _rentPaymentRepositoryMock.Verify(r => r.MarkReceiptAsEmailedAsync(It.IsAny<Guid>(), It.IsAny<DateTimeOffset>()), Times.Never);
        }

        [Test]
        public async Task GetReceiptAsync_OnlyTenantDownloadDeliversTheReceipt()
        {
            await _receiptService.GetOwnerReceiptAsync(_owner.Id, _rentPayment.Id);
            _rentPaymentRepositoryMock.Verify(r => r.MarkReceiptAsDeliveredAsync(It.IsAny<Guid>(), It.IsAny<DateTimeOffset>()), Times.Never);

            await _receiptService.GetTenantReceiptAsync(_tenant.Id, _rentPayment.Id);
            _rentPaymentRepositoryMock.Verify(r => r.MarkReceiptAsDeliveredAsync(_rentPayment.Id, Now), Times.Once);
            _rentPaymentRepositoryMock.Verify(r => r.MarkReceiptAsEmailedAsync(It.IsAny<Guid>(), It.IsAny<DateTimeOffset>()), Times.Never);
        }

        [Test]
        public async Task SendReceiptAsync_PaymentOfAnotherOwner_DoNotSendEmail()
        {
            var response = await _receiptService.SendReceiptAsync(Guid.NewGuid(), _rentPayment.Id);

            response.Error.ShouldBe(RentPaymentErrors.RentPaymentDoesNotBelongToUser);
            _emailServiceMock.Verify(s => s.SendEmailAsync(It.IsAny<EmailMessage>()), Times.Never);
        }
    }
}
