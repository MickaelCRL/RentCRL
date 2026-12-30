using Moq;
using RentCRL.Application.PaymentAccounts;
using RentCRL.Domain.Base;
using RentCRL.Domain.Contracts;
using RentCRL.Domain.PaymentAccounts;
using RentCRL.Domain.Properties;
using RentCRL.Domain.Results;
using RentCRL.Domain.Users;
using RentCRL.Tests.Utils;
using Shouldly;

namespace RentCRL.Application.Tests.Unit.PaymentAccounts
{
    public class PaymentAccountServiceTests
    {
        private const string AccountId = "acct_123";
        private const string ReturnUrl = "http://localhost:5173/payment-account";
        private const string Link = "https://connect.stripe.com/setup/123";

        private static readonly DateTimeOffset Now = new(2026, 3, 10, 9, 0, 0, TimeSpan.Zero);
        private static readonly DateOnly Today = new(2026, 3, 10);
        private static readonly VirtualIban Iban = new("cus_1", "FR7630001007941234567890185", "TESTFRPP", "SCI Les Lilas", Now);

        private Mock<IDateTimeProvider> _dateTimeProviderMock;
        private Mock<IUserRepository> _userRepositoryMock;
        private Mock<IContractRepository> _contractRepositoryMock;
        private Mock<IPropertyRepository> _propertyRepositoryMock;
        private Mock<IPaymentAccountProvider> _paymentAccountProviderMock;
        private PaymentAccountService _paymentAccountService;

        [SetUp]
        public void Setup()
        {
            _dateTimeProviderMock = new Mock<IDateTimeProvider>();
            _dateTimeProviderMock.Setup(p => p.UtcNow).Returns(Now);
            _userRepositoryMock = new Mock<IUserRepository>();
            _contractRepositoryMock = new Mock<IContractRepository>();
            _propertyRepositoryMock = new Mock<IPropertyRepository>();
            _paymentAccountProviderMock = new Mock<IPaymentAccountProvider>();
            _paymentAccountService = new PaymentAccountService(
                _dateTimeProviderMock.Object,
                _userRepositoryMock.Object,
                _contractRepositoryMock.Object,
                _propertyRepositoryMock.Object,
                _paymentAccountProviderMock.Object,
                new PaymentAccountSettings { AppBaseUrl = "http://localhost:5173/" }
            );
        }

        private User SetupOwner(string paymentAccountId)
        {
            var owner = OwnerBuilder.Build().WithPaymentAccountId(paymentAccountId).Create();
            _userRepositoryMock
                .Setup(r => r.GetByIdAsync(owner.Id))
                .ReturnsAsync(owner);

            return owner;
        }

        [Test]
        public async Task StartOnboardingAsync_NoAccount_CreateAccountAndReturnLink()
        {
            var owner = SetupOwner(null);
            _paymentAccountProviderMock
                .Setup(p => p.CreateAccountAsync(owner))
                .ReturnsAsync(Result.Success(AccountId));
            _paymentAccountProviderMock
                .Setup(p => p.CreateOnboardingLinkAsync(AccountId, ReturnUrl))
                .ReturnsAsync(Result.Success(Link));

            var response = await _paymentAccountService.StartOnboardingAsync(owner.Id);

            response.Value.ShouldBe(Link);
            _userRepositoryMock.Verify(r => r.AssignPaymentAccountAsync(owner.Id, AccountId), Times.Once);
        }

        [Test]
        public async Task StartOnboardingAsync_AccountExists_ReuseAccount()
        {
            var owner = SetupOwner(AccountId);
            _paymentAccountProviderMock
                .Setup(p => p.CreateOnboardingLinkAsync(AccountId, ReturnUrl))
                .ReturnsAsync(Result.Success(Link));

            var response = await _paymentAccountService.StartOnboardingAsync(owner.Id);

            response.Value.ShouldBe(Link);
            _paymentAccountProviderMock.Verify(p => p.CreateAccountAsync(It.IsAny<User>()), Times.Never);
            _userRepositoryMock.Verify(r => r.AssignPaymentAccountAsync(It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task StartOnboardingAsync_ProviderFails_ReturnFailureWithoutSaving()
        {
            var owner = SetupOwner(null);
            _paymentAccountProviderMock
                .Setup(p => p.CreateAccountAsync(owner))
                .ReturnsAsync(Result.Failure<string>(PaymentAccountErrors.PaymentProviderUnavailable));

            var response = await _paymentAccountService.StartOnboardingAsync(owner.Id);

            response.Error.ShouldBe(PaymentAccountErrors.PaymentProviderUnavailable);
            _userRepositoryMock.Verify(r => r.AssignPaymentAccountAsync(It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task StartOnboardingAsync_OwnerNotExist_ReturnFailure()
        {
            var response = await _paymentAccountService.StartOnboardingAsync(Guid.NewGuid());

            response.Error.ShouldBe(UserErrors.CouldNotFindUserWithId);
        }

        [Test]
        public async Task GetOverviewAsync_NoAccount_ReturnNotCreated()
        {
            var owner = SetupOwner(null);

            var response = await _paymentAccountService.GetOverviewAsync(owner.Id);

            response.Value.Status.ShouldBe(PaymentAccountStatus.NotCreated);
        }

        [Test]
        public async Task GetOverviewAsync_AccountNotActive_DoNotIssueIbans()
        {
            var owner = SetupOwner(AccountId);
            SetupStatus(PaymentAccountStatus.InReview);

            var response = await _paymentAccountService.GetOverviewAsync(owner.Id);

            response.Value.Status.ShouldBe(PaymentAccountStatus.InReview);
            _paymentAccountProviderMock.Verify(p => p.CreateVirtualIbanAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task GetOverviewAsync_AccountActive_IssueMissingIbansOfCurrentLeases()
        {
            var owner = SetupOwner(AccountId);
            SetupStatus(PaymentAccountStatus.Active);
            var withoutIban = ContractBuilder.Build().WithDates(Today.AddYears(-1), null).Create();
            var withIban = ContractBuilder.Build().WithDates(Today.AddYears(-1), null).WithVirtualIban("cus_2", Now).Create();
            var ended = ContractBuilder.Build().WithDates(Today.AddYears(-2), Today.AddYears(-1)).Create();
            _contractRepositoryMock.Setup(r => r.GetContractsByOwnerIdAsync(owner.Id)).ReturnsAsync([withoutIban, withIban, ended]);
            _paymentAccountProviderMock
                .Setup(p => p.CreateVirtualIbanAsync(AccountId, It.IsAny<Guid>(), It.IsAny<string>()))
                .ReturnsAsync(Result.Success(Iban));

            var response = await _paymentAccountService.GetOverviewAsync(owner.Id);

            response.Value.FamilyAllowanceFundIban.ShouldBe(Iban);
            response.Value.ContractIbans.Select(c => c.ContractId).ShouldBe([withoutIban.Id, withIban.Id], ignoreOrder: true);
            _userRepositoryMock.Verify(r => r.AssignFamilyAllowanceFundIbanAsync(owner.Id, Iban), Times.Once);
            _contractRepositoryMock.Verify(r => r.AssignVirtualIbanAsync(withoutIban.Id, Iban), Times.Once);
            _contractRepositoryMock.Verify(r => r.AssignVirtualIbanAsync(It.IsAny<Guid>(), It.IsAny<VirtualIban>()), Times.Once);
        }

        private void SetupStatus(PaymentAccountStatus status)
        {
            _paymentAccountProviderMock
                .Setup(p => p.GetStatusAsync(AccountId))
                .ReturnsAsync(Result.Success(status));
        }
    }
}
