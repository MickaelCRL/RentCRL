using RentCRL.Domain.Contracts;
using RentCRL.Domain.RentPayments;
using RentCRL.Domain.Users;

namespace RentCRL.Domain.BankTransfers
{
    // Decides which rents a transfer pays. When the amount is not the expected one it allocates nothing:
    // a receipt has a legal value, so an unclear transfer is left to the owner.
    public static class TransferAllocator
    {
        // From this day of the month, a transfer may pay the next month in advance
        public const int EarlyPaymentDay = 20;

        // Pays the oldest unpaid month first. A rent can be paid in several transfers.
        public static List<TransferAllocation> AllocateTenantTransfer(
            Contract contract,
            decimal amount,
            DateOnly receivedOn,
            IReadOnlyCollection<BankTransfer> transfers,
            IReadOnlyCollection<RentPayment> rentPayments
        )
        {
            if (!contract.TenantId.HasValue || contract.VirtualIban == null)
                return [];

            var period = GetPayablePeriods(contract, receivedOn, transfers)
                .FirstOrDefault(p => !IsPaid(contract, p, rentPayments)
                    && GetReceivedAmount(transfers, contract.Id, p, BankTransferSource.Tenant) < RentCalculator.ComputeDue(contract, p).TenantAmount);
            if (period == null)
                return [];

            var due = RentCalculator.ComputeDue(contract, period);
            var received = GetReceivedAmount(transfers, contract.Id, period, BankTransferSource.Tenant) + amount;
            var isWithinTenantShare = received <= due.TenantAmount;
            // Without housing aid this month, the tenant pays the whole rent
            var isWholeRent = received == due.Total
                && GetReceivedAmount(transfers, contract.Id, period, BankTransferSource.FamilyAllowanceFund) == 0;

            return isWithinTenantShare || isWholeRent
                ? [new TransferAllocation(contract.Id, period.ToString(), amount)]
                : [];
        }

        // The family allowance fund pays in arrears and names the tenant in the label: both the name and the amount must match.
        // Without any name, only the exact total of several tenants is accepted, as one transfer may pay for all of them.
        public static List<TransferAllocation> AllocateHousingAid(
            IReadOnlyCollection<Contract> contracts,
            IReadOnlyCollection<Tenant> tenants,
            string label,
            decimal amount,
            DateOnly receivedOn,
            IReadOnlyCollection<BankTransfer> transfers,
            IReadOnlyCollection<RentPayment> rentPayments
        )
        {
            var current = RentPeriod.From(receivedOn);
            RentPeriod[] periods = receivedOn.Day >= EarlyPaymentDay ? [current.Previous(), current] : [current.Previous()];

            var namedTenantIds = GetNamedTenantIds(tenants, label);

            foreach (var period in periods)
            {
                var expected = contracts
                    .Where(c => c.TenantId.HasValue
                        && (namedTenantIds.Count == 0 || namedTenantIds.Contains(c.TenantId.Value))
                        && c.VirtualIban != null
                        && GetFirstPeriod(c).FirstDay <= period.FirstDay
                        && RentCalculator.IsActiveDuring(c, period)
                        && !IsPaid(c, period, rentPayments)
                        && GetReceivedAmount(transfers, c.Id, period, BankTransferSource.FamilyAllowanceFund) == 0)
                    .Select(c => new TransferAllocation(c.Id, period.ToString(), RentCalculator.ComputeDue(c, period).FamilyAllowanceFundAmount))
                    .Where(a => a.Amount > 0)
                    .ToList();

                var isNamedOrGrouped = namedTenantIds.Count > 0 || expected.Count > 1;
                if (isNamedOrGrouped && expected.Sum(a => a.Amount) == amount)
                    return expected;

                // Tenants with the same name, or one tenant with several leases: the amount decides
                var sameAmount = expected.Where(a => a.Amount == amount).ToList();
                if (namedTenantIds.Count > 0 && sameAmount.Count == 1)
                    return sameAmount;
            }

            return [];
        }

        // The owner knows which rents an unclear transfer pays. Each month first gets what this payer owes, oldest first,
        // then the money left completes the same months. Money above the rents stays unallocated.
        public static List<TransferAllocation> AllocateToSelectedRents(
            BankTransfer transfer,
            IReadOnlyCollection<Contract> contracts,
            IReadOnlyCollection<SelectedRent> selectedRents,
            IReadOnlyCollection<BankTransfer> transfers
        )
        {
            var rents = selectedRents.OrderBy(r => r.Period.FirstDay).ToList();
            var payerShares = new List<decimal>();
            var missingAmounts = new List<decimal>();

            foreach (var rent in rents)
            {
                var due = RentCalculator.ComputeDue(contracts.Single(c => c.Id == rent.ContractId), rent.Period);
                var tenantAmount = GetReceivedAmount(transfers, rent.ContractId, rent.Period, BankTransferSource.Tenant);
                var housingAid = GetReceivedAmount(transfers, rent.ContractId, rent.Period, BankTransferSource.FamilyAllowanceFund);

                var missing = Math.Max(0, due.Total - tenantAmount - housingAid);
                var payerShare = transfer.Source == BankTransferSource.Tenant
                    ? due.TenantAmount - tenantAmount
                    : due.FamilyAllowanceFundAmount - housingAid;

                missingAmounts.Add(missing);
                payerShares.Add(Math.Clamp(payerShare, 0, missing));
            }

            var left = transfer.Amount;
            var amounts = new decimal[rents.Count];
            foreach (var limits in new[] { payerShares, missingAmounts })
            {
                for (var i = 0; i < rents.Count; i++)
                {
                    var added = Math.Min(left, limits[i] - amounts[i]);
                    amounts[i] += added;
                    left -= added;
                }
            }

            return rents
                .Select((rent, i) => new TransferAllocation(rent.ContractId, rent.Period.ToString(), amounts[i]))
                .Where(a => a.Amount > 0)
                .ToList();
        }

        public static decimal GetReceivedAmount(IEnumerable<BankTransfer> transfers, Guid contractId, RentPeriod period, BankTransferSource source)
        {
            return transfers
                .Where(t => t.Source == source)
                .SelectMany(t => t.Allocations)
                .Where(a => a.ContractId == contractId && a.Period == period.ToString())
                .Sum(a => a.Amount);
        }

        // Housing aid to print on the receipt when the rent is fully received, null while something is missing
        public static decimal? GetSettledHousingAid(RentDue due, decimal tenantAmount, decimal housingAid)
        {
            return tenantAmount + housingAid >= due.Total
                ? Math.Min(housingAid, due.Total)
                : null;
        }

        private static HashSet<Guid> GetNamedTenantIds(IReadOnlyCollection<Tenant> tenants, string label)
        {
            var named = tenants.Where(t => TransferLabel.ContainsName(label, t.LastName)).ToList();

            // The first name tells apart tenants with the same last name, when the label gives it
            var namedByFirstName = named.Where(t => TransferLabel.ContainsName(label, t.FirstName)).ToList();
            return (namedByFirstName.Count > 0 ? namedByFirstName : named).Select(t => t.Id).ToHashSet();
        }

        private static List<RentPeriod> GetPayablePeriods(Contract contract, DateOnly receivedOn, IReadOnlyCollection<BankTransfer> transfers)
        {
            var current = RentPeriod.From(receivedOn);
            var first = GetFirstPeriod(contract);

            // The month the IBAN was issued may have been paid the old way, without being recorded:
            // later transfers only complete it when the tenant had started paying it on this IBAN
            if (first.FirstDay < current.FirstDay && GetReceivedAmount(transfers, contract.Id, first, BankTransferSource.Tenant) == 0)
                first = first.Next();

            var periods = new List<RentPeriod>();
            for (var period = first; period.FirstDay <= current.FirstDay; period = period.Next())
                periods.Add(period);

            if (receivedOn.Day >= EarlyPaymentDay || !RentCalculator.IsActiveDuring(contract, current))
                periods.Add(current.Next());

            return periods.Where(p => RentCalculator.IsActiveDuring(contract, p)).ToList();
        }

        private static RentPeriod GetFirstPeriod(Contract contract)
        {
            return RentPeriod.From(DateOnly.FromDateTime(contract.VirtualIban.CreatedAt.UtcDateTime));
        }

        private static bool IsPaid(Contract contract, RentPeriod period, IEnumerable<RentPayment> rentPayments)
        {
            return rentPayments.Any(p => p.ContractId == contract.Id && p.Period == period.ToString());
        }
    }
}
