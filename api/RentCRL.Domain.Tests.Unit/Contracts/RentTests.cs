using RentCRL.Domain.Contracts;
using RentCRL.Domain.RentPayments;
using Shouldly;

namespace RentCRL.Domain.Tests.Unit.Contracts
{
    public class RentTests
    {
        [TestCase(0, 0, 0)]
        [TestCase(-1, 0, 0)]
        [TestCase(800, -1, 0)]
        [TestCase(800, 0, -1)]
        public void Constructor_InvalidAmounts_ThrowArgumentException(int amount, int charges, int familyAllowanceFundAmount)
        {
            Should.Throw<ArgumentException>(() =>
                new Rent(Guid.NewGuid(), new RentPeriod(2026, 1), amount, charges, familyAllowanceFundAmount, RentChangeReason.Initial));
        }
    }
}
