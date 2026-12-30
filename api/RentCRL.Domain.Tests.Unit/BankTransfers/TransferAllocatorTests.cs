using RentCRL.Domain.BankTransfers;
using RentCRL.Domain.Contracts;
using RentCRL.Domain.RentPayments;
using RentCRL.Domain.Users;
using RentCRL.Tests.Utils;
using Shouldly;

namespace RentCRL.Domain.Tests.Unit.BankTransfers
{
    // Rent 800 + charges 50, housing aid 200: the tenant pays 650
    public class TransferAllocatorTests
    {
        private static readonly Guid OwnerId = Guid.NewGuid();
        private static readonly DateTimeOffset IbanCreatedAt = new(2026, 1, 10, 0, 0, 0, TimeSpan.Zero);
        private int _transactionCount;

        private static Contract CreateContract(decimal housingAid = 200m, DateOnly? startDate = null, bool hasTenant = true) => ContractBuilder.Build()
            .WithOwnerId(OwnerId)
            .WithTenantId(hasTenant ? Guid.NewGuid() : null)
            .WithRent(800m, 50m)
            .WithFamilyAllowanceFundAmount(housingAid)
            .WithDates(startDate ?? new DateOnly(2025, 1, 1), null)
            .WithVirtualIban("cus_1", IbanCreatedAt)
            .Create();

        private BankTransfer Transfer(Contract contract, RentPeriod period, decimal amount, BankTransferSource source = BankTransferSource.Tenant) => new(
            OwnerId, contract.Id, source, $"ccsbtxn_{++_transactionCount}", amount, null, null, null, IbanCreatedAt,
            [new TransferAllocation(contract.Id, period, amount)]);

        private static RentPayment Payment(Contract contract, int month) => new(
            contract.Id, OwnerId, contract.TenantId!.Value, contract.PropertyId, Guid.NewGuid(), new RentPeriod(2026, month),
            new DateOnly(2026, month, 1), new DateOnly(2026, month, 28),
            800m, 50m, 200m, new DateTimeOffset(2026, month, 3, 0, 0, 0, TimeSpan.Zero));

        [Test]
        public void AllocateTenantTransfer_TenantShare_PayCurrentMonth()
        {
            var contract = CreateContract();

            var result = TransferAllocator.AllocateTenantTransfer(contract, 650m, new DateOnly(2026, 2, 3), [], []);

            result.ShouldBe([new TransferAllocation(contract.Id, new RentPeriod(2026, 2), 650m)]);
        }

        [Test]
        public void AllocateTenantTransfer_WholeRentWithoutHousingAid_PayCurrentMonth()
        {
            var contract = CreateContract();

            var result = TransferAllocator.AllocateTenantTransfer(contract, 850m, new DateOnly(2026, 2, 3), [], []);

            result.ShouldBe([new TransferAllocation(contract.Id, new RentPeriod(2026, 2), 850m)]);
        }

        [Test]
        public void AllocateTenantTransfer_SecondPart_CompleteSameMonth()
        {
            var contract = CreateContract();

            var result = TransferAllocator.AllocateTenantTransfer(contract, 350m, new DateOnly(2026, 2, 8), [Transfer(contract, new RentPeriod(2026, 2), 300m)], []);

            result.ShouldBe([new TransferAllocation(contract.Id, new RentPeriod(2026, 2), 350m)]);
        }

        [TestCase(700)]
        [TestCase(1300)]
        public void AllocateTenantTransfer_UnexpectedAmount_ReturnEmpty(int amount)
        {
            var result = TransferAllocator.AllocateTenantTransfer(CreateContract(), amount, new DateOnly(2026, 2, 3), [], []);

            result.ShouldBeEmpty();
        }

        [Test]
        public void AllocateTenantTransfer_PreviousMonthUnpaid_PayOldestMonthFirst()
        {
            var contract = CreateContract();

            var result = TransferAllocator.AllocateTenantTransfer(contract, 650m, new DateOnly(2026, 3, 3), [], []);

            result.ShouldBe([new TransferAllocation(contract.Id, new RentPeriod(2026, 2), 650m)]);
        }

        [Test]
        public void AllocateTenantTransfer_IbanMonthPartlyPaid_CompleteThatMonth()
        {
            var contract = CreateContract();

            var result = TransferAllocator.AllocateTenantTransfer(contract, 350m, new DateOnly(2026, 2, 2), [Transfer(contract, new RentPeriod(2026, 1), 300m)], []);

            result.ShouldBe([new TransferAllocation(contract.Id, new RentPeriod(2026, 1), 350m)]);
        }

        [Test]
        public void AllocateTenantTransfer_EndOfMonthAlreadyPaid_PayNextMonth()
        {
            var contract = CreateContract();

            var result = TransferAllocator.AllocateTenantTransfer(contract, 650m, new DateOnly(2026, 2, 28), [], [Payment(contract, 2)]);

            result.ShouldBe([new TransferAllocation(contract.Id, new RentPeriod(2026, 3), 650m)]);
        }

        [Test]
        public void AllocateTenantTransfer_PaidTwiceAtBeginningOfMonth_ReturnEmpty()
        {
            var contract = CreateContract();

            var result = TransferAllocator.AllocateTenantTransfer(contract, 650m, new DateOnly(2026, 2, 5), [], [Payment(contract, 2)]);

            result.ShouldBeEmpty();
        }

        [Test]
        public void AllocateTenantTransfer_LeaseStartsNextMonth_PayFirstMonth()
        {
            var contract = CreateContract(housingAid: 0, startDate: new DateOnly(2026, 3, 1));

            var result = TransferAllocator.AllocateTenantTransfer(contract, 850m, new DateOnly(2026, 2, 12), [], []);

            result.ShouldBe([new TransferAllocation(contract.Id, new RentPeriod(2026, 3), 850m)]);
        }

        [Test]
        public void AllocateTenantTransfer_NoTenant_ReturnEmpty()
        {
            var result = TransferAllocator.AllocateTenantTransfer(CreateContract(hasTenant: false), 650m, new DateOnly(2026, 2, 3), [], []);

            result.ShouldBeEmpty();
        }

        private static User CreateTenant(Contract contract, string firstName, string lastName) => TenantBuilder.Build()
            .WithId(contract.TenantId!.Value)
            .WithFirstName(firstName)
            .WithLastName(lastName)
            .Create();

        // Paul Durand receives 200 and Lea Martin 150, for February paid in March
        private static List<TransferAllocation> AllocateHousingAid(Contract paul, Contract lea, string label, decimal amount, params BankTransfer[] transfers)
        {
            User[] tenants = [CreateTenant(paul, "Paul", "Durand"), CreateTenant(lea, "Léa", "Martin")];
            return TransferAllocator.AllocateHousingAid([paul, lea], tenants, label, amount, new DateOnly(2026, 3, 5), transfers, []);
        }

        [Test]
        public void AllocateHousingAid_NameAndAmountMatch_PayPreviousMonthOfThatLease()
        {
            var (paul, lea) = (CreateContract(200m), CreateContract(150m));

            var result = AllocateHousingAid(paul, lea, "CAF LOYER POUR MARTIN", 150m);

            result.ShouldBe([new TransferAllocation(lea.Id, new RentPeriod(2026, 2), 150m)]);
        }

        [Test]
        public void AllocateHousingAid_SameAmountForTwoTenants_NameDecides()
        {
            var (paul, lea) = (CreateContract(200m), CreateContract(200m));

            var result = AllocateHousingAid(paul, lea, "CAF LOYER POUR MARTIN", 200m);

            result.ShouldBe([new TransferAllocation(lea.Id, new RentPeriod(2026, 2), 200m)]);
        }

        [TestCase("CAF LOYER POUR DURAND", 150)]
        [TestCase("CAF LOYER POUR DUPONT", 150)]
        [TestCase("CAF LOYER", 150)]
        [TestCase(null, 150)]
        [TestCase("CAF LOYER POUR DURAND", 350)]
        public void AllocateHousingAid_NameOrAmountDoesNotMatch_ReturnEmpty(string? label, int amount)
        {
            AllocateHousingAid(CreateContract(200m), CreateContract(150m), label!, amount).ShouldBeEmpty();
        }

        [TestCase("CAF LOYERS")]
        [TestCase("CAF DURAND MARTIN")]
        public void AllocateHousingAid_ExactTotalOfAllTenants_PayEachLease(string label)
        {
            var (paul, lea) = (CreateContract(200m), CreateContract(150m));

            var result = AllocateHousingAid(paul, lea, label, 350m);

            result.ShouldBe([new TransferAllocation(paul.Id, new RentPeriod(2026, 2), 200m), new TransferAllocation(lea.Id, new RentPeriod(2026, 2), 150m)]);
        }

        [Test]
        public void AllocateHousingAid_AlreadyReceived_ReturnEmpty()
        {
            var (paul, lea) = (CreateContract(200m), CreateContract(200m));
            var received = Transfer(paul, new RentPeriod(2026, 2), 200m, BankTransferSource.FamilyAllowanceFund);

            AllocateHousingAid(paul, lea, "CAF LOYER POUR DURAND", 200m, received).ShouldBeEmpty();
        }

        [TestCase("CAF DURAND MARIE", true)]
        [TestCase("CAF DURAND", false)]
        public void AllocateHousingAid_SameLastNameAndAmount_FirstNameDecides(string label, bool isAllocated)
        {
            var (paul, marie) = (CreateContract(200m), CreateContract(200m));
            User[] tenants = [CreateTenant(paul, "Paul", "Durand"), CreateTenant(marie, "Marie", "Durand")];

            var result = TransferAllocator.AllocateHousingAid([paul, marie], tenants, label, 200m, new DateOnly(2026, 3, 5), [], []);

            result.ShouldBe(isAllocated ? [new TransferAllocation(marie.Id, new RentPeriod(2026, 2), 200m)] : []);
        }

        [TestCase("caf loyer pour celine lefevre-roy", "Lefèvre Roy", true)]
        [TestCase("CAF LOYER POUR MARTINEZ", "Martin", false)]
        [TestCase("CAF LOYER", "", false)]
        [TestCase("", "Martin", false)]
        public void ContainsName_IgnoreCaseAccentsAndHyphens(string label, string name, bool expected)
        {
            TransferLabel.ContainsName(label, name).ShouldBe(expected);
        }

        // Transfer amount, then what February and March get
        [TestCase(300, 300, 0)]
        [TestCase(1300, 650, 650)]
        [TestCase(1400, 750, 650)]
        [TestCase(2000, 850, 850)]
        public void AllocateToSelectedRents_PayTenantShareOfEachMonthFirst(int amount, int february, int march)
        {
            var contract = CreateContract();
            var transfer = new BankTransfer(OwnerId, contract.Id, BankTransferSource.Tenant, "ccsbtxn_review", amount, null, null, null, IbanCreatedAt, []);
            SelectedRent[] rents = [new(contract.Id, new RentPeriod(2026, 3)), new(contract.Id, new RentPeriod(2026, 2))];

            var result = TransferAllocator.AllocateToSelectedRents(transfer, [contract], rents, []);

            result.Where(a => a.Period == new RentPeriod(2026, 2)).Sum(a => a.Amount).ShouldBe(february);
            result.Where(a => a.Period == new RentPeriod(2026, 3)).Sum(a => a.Amount).ShouldBe(march);
            result.ShouldAllBe(a => a.Amount > 0);
        }

        [Test]
        public void AllocateToSelectedRents_HousingAidHigherThanExpected_CompleteTheRent()
        {
            var contract = CreateContract();
            var transfer = new BankTransfer(OwnerId, null, BankTransferSource.FamilyAllowanceFund, "ccsbtxn_review", 230m, null, null, null, IbanCreatedAt, []);

            var result = TransferAllocator.AllocateToSelectedRents(transfer, [contract], [new(contract.Id, new RentPeriod(2026, 2))], [Transfer(contract, new RentPeriod(2026, 2), 630m)]);

            result.ShouldBe([new TransferAllocation(contract.Id, new RentPeriod(2026, 2), 220m)]);
        }

        [TestCase(650, 200, 200)]
        [TestCase(850, 0, 0)]
        [TestCase(650, 0, null)]
        [TestCase(300, 200, null)]
        [TestCase(0, 200, null)]
        [TestCase(670, 180, 180)]
        [TestCase(700, 200, 200)]
        public void GetSettledHousingAid_ReturnAidOnceEverythingIsReceived(int tenantAmount, int housingAid, int? expected)
        {
            var due = RentCalculator.ComputeDue(CreateContract(), new RentPeriod(2026, 2));

            TransferAllocator.GetSettledHousingAid(due, tenantAmount, housingAid).ShouldBe(expected);
        }
    }
}
