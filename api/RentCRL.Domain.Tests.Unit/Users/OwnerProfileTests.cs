using RentCRL.Domain.Users;
using RentCRL.Tests.Utils;
using Shouldly;

namespace RentCRL.Domain.Tests.Unit.Users
{
    public class OwnerProfileTests
    {
        [Test]
        public void LandlordName_OwnerIsPerson_ReturnFirstAndLastName()
        {
            var owner = OwnerBuilder.Build().Create();

            owner.LandlordName.ShouldBe($"{owner.FirstName} {owner.LastName}");
        }

        [Test]
        public void LandlordName_OwnerIsCompany_ReturnCompanyName()
        {
            var owner = OwnerBuilder.Build().WithCompany("SCI Les Lilas", "123456789").Create();

            owner.LandlordName.ShouldBe("SCI Les Lilas");
        }

        [TestCase("SCI Les Lilas", "")]
        [TestCase("", "123456789")]
        [TestCase("SCI Les Lilas", "12345")]
        public void Company_InvalidArgument_ThrowArgumentException(string name, string siren)
        {
            Should.Throw<ArgumentException>(() => new Company(name, siren));
        }

        [Test]
        public void OwnerProfile_AddressIsNull_ThrowArgumentNullException()
        {
            Should.Throw<ArgumentNullException>(() => new OwnerProfile(null!)).ParamName.ShouldBe("address");
        }
    }
}
