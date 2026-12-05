using Newtonsoft.Json;

namespace RentCRL.Domain.Users
{
    public class Tenant : User
    {
        public Tenant(Guid id, string auth0Id, string firstName, string lastName, string email, string phoneNumber)
            : base(id, auth0Id, firstName, lastName, email, phoneNumber, nameof(Tenant))
        { }

        [JsonConstructor]
        public Tenant
        (
            Guid id,
            string auth0Id,
            string firstName,
            string lastName,
            string email,
            string phoneNumber,
            DateTimeOffset? created,
            DateTimeOffset? modified
        )
          : base(id, auth0Id, firstName, lastName, email, phoneNumber, nameof(Tenant), created, modified)
        { }
    }
}
