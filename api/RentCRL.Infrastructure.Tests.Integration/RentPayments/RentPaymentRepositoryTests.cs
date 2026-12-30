using RentCRL.Domain.RentPayments;
using RentCRL.Infrastructure.RentPayments;
using Serilog;
using Shouldly;

namespace RentCRL.Infrastructure.Tests.Integration.RentPayments
{
    public class RentPaymentRepositoryTests : BaseTests
    {
        private RentPaymentRepository _rentPaymentRepository;
        private RentPayment _march;
        private RentPayment _april;

        [SetUp]
        public async Task SetUp()
        {
            await BaseSetUp();
            var silentLogger = new LoggerConfiguration().CreateLogger();
            _rentPaymentRepository = new RentPaymentRepository(_cosmosDbTestEnvironment.Settings, _cosmosDbTestEnvironment.Client, silentLogger);

            var contractId = Guid.NewGuid();
            var ownerId = Guid.NewGuid();
            var tenantId = Guid.NewGuid();
            _march = CreateRentPayment(contractId, ownerId, tenantId, 3);
            _april = CreateRentPayment(contractId, ownerId, tenantId, 4);
            var unrelated = CreateRentPayment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 3);

            foreach (var rentPayment in new[] { _march, _april, unrelated })
                await _rentPaymentRepository.AddAsync(rentPayment);
        }

        [Test]
        public async Task AddIfNotExistsAsync_SameMonthRecordedAtTheSameTime_RecordsOnlyOne()
        {
            var contractId = Guid.NewGuid();
            var ownerId = Guid.NewGuid();
            var tenantId = Guid.NewGuid();

            var results = await Task.WhenAll(Enumerable.Range(0, 5)
                .Select(_ => _rentPaymentRepository.AddIfNotExistsAsync(CreateRentPayment(contractId, ownerId, tenantId, 3))));

            results.Count(r => r != null).ShouldBe(1);
            (await _rentPaymentRepository.GetByContractIdAsync(contractId)).ShouldHaveSingleItem();
        }

        [Test]
        public async Task GetByOwnerIdAsync_ReturnsOwnerPayments()
        {
            var result = await _rentPaymentRepository.GetByOwnerIdAsync(_march.OwnerId);

            result.Select(p => p.Id).ShouldBe([_march.Id, _april.Id], ignoreOrder: true);
        }

        [Test]
        public async Task GetByOwnerIdAndPeriodAsync_ReturnsPaymentsOfTheMonth()
        {
            var result = await _rentPaymentRepository.GetByOwnerIdAndPeriodAsync(_march.OwnerId, new RentPeriod(2026, 3));

            result.ShouldBeEquivalentTo(new List<RentPayment> { _march });
        }

        [Test]
        public async Task GetByTenantIdAsync_ReturnsTenantPayments()
        {
            var result = await _rentPaymentRepository.GetByTenantIdAsync(_march.TenantId);

            result.Select(p => p.Id).ShouldBe([_march.Id, _april.Id], ignoreOrder: true);
        }

        [Test]
        public async Task GetByContractIdAsync_ReturnsContractPayments()
        {
            var result = await _rentPaymentRepository.GetByContractIdAsync(_march.ContractId);

            result.Select(p => p.Id).ShouldBe([_march.Id, _april.Id], ignoreOrder: true);
        }

        [Test]
        public async Task GetByContractIdAndPeriodAsync_PaymentExists_ReturnsPayment()
        {
            var result = await _rentPaymentRepository.GetByContractIdAndPeriodAsync(_april.ContractId, new RentPeriod(2026, 4));

            result.ShouldBeEquivalentTo(_april);
        }

        [Test]
        public async Task GetByContractIdAndPeriodAsync_PaymentNotExist_ReturnsNull()
        {
            var result = await _rentPaymentRepository.GetByContractIdAndPeriodAsync(_april.ContractId, new RentPeriod(2026, 5));

            result.ShouldBeNull();
        }

        [Test]
        public async Task MarkReceipt_PaymentExists_StoresDates()
        {
            var deliveredAt = new DateTimeOffset(2026, 3, 4, 8, 0, 0, TimeSpan.Zero);

            await _rentPaymentRepository.MarkReceiptAsDeliveredAsync(_march.Id, deliveredAt);
            await _rentPaymentRepository.MarkReceiptAsEmailedAsync(_march.Id, deliveredAt.AddDays(1));

            var result = await _rentPaymentRepository.GetByIdAsync(_march.Id);
            result.ReceiptDeliveredAt.ShouldBe(deliveredAt);
            result.ReceiptEmailedAt.ShouldBe(deliveredAt.AddDays(1));
            result.Total.ShouldBe(_march.Total);
        }

        private static RentPayment CreateRentPayment(Guid contractId, Guid ownerId, Guid tenantId, int month)
        {
            return new RentPayment(
                contractId, ownerId, tenantId, Guid.NewGuid(), Guid.NewGuid(), new RentPeriod(2026, month),
                new DateOnly(2026, month, 1),
                new DateOnly(2026, month, DateTime.DaysInMonth(2026, month)),
                800m, 50m, 200m, new DateTimeOffset(2026, month, 3, 10, 0, 0, TimeSpan.Zero)
            );
        }
    }
}
