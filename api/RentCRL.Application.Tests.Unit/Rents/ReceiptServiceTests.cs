using Moq;
using RentCRL.Application.Rents;
using RentCRL.Domain.Base;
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
            receipt.TenantFullName.ShouldBe($"{_tenant.FirstName} {_tenant.LastName}");
            receipt.PropertyAddress.ShouldBe(_property.Address);
            receipt.Total.ShouldBe(850m);
            receipt.TenantAmount.ShouldBe(650m);
            receipt.IssuedAt.ShouldBe(new DateOnly(2026, 3, 10));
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
