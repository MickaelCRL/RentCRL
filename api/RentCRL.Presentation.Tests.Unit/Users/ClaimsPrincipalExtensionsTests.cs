using RentCRL.Presentation.Users;
using System.Security.Claims;

namespace RentCRL.Presentation.Tests.Unit.Users
{
    public class ClaimsPrincipalExtensionsTests
    {
        [TestCase("true", true)]
        [TestCase("false", false)]
        [TestCase(null, false)]
        public void IsEmailVerified_ReturnTrueOnlyWhenAuth0ConfirmsIt(string? value, bool expected)
        {
            List<Claim> claims = value == null ? [] : [new Claim(ClaimsPrincipalExtensions.EmailVerifiedClaim, value)];
            var user = new ClaimsPrincipal(new ClaimsIdentity(claims));

            Assert.That(user.IsEmailVerified(), Is.EqualTo(expected));
        }
    }
}
