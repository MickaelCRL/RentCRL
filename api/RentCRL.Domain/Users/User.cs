using Newtonsoft.Json;
using RentCRL.Domain.Base;

namespace RentCRL.Domain.Users
{
    public class User : Entity
    {
        public string Auth0Id { get; private set; }
        public string FirstName { get; private set; }
        public string LastName { get; private set; }
        public string Email { get; private set; }
        public string PhoneNumber { get; private set; }
        // Empty until the user accepts an invitation or decides to rent out a property
        public IReadOnlyList<Role> Roles { get; private set; }
        // Only for owners
        public OwnerProfile OwnerProfile { get; private set; }

        [JsonIgnore]
        public bool IsOwner => Roles.Contains(Role.Owner);

        [JsonIgnore]
        public bool IsTenant => Roles.Contains(Role.Tenant);

        [JsonIgnore]
        public string FullName => $"{FirstName} {LastName}";

        // Legal landlord: the company when there is one, otherwise the person
        [JsonIgnore]
        public string LandlordName => OwnerProfile?.Company?.Name ?? FullName;

        public User(
            Guid id,
            string auth0Id,
            string firstName,
            string lastName,
            string email,
            string phoneNumber,
            List<Role> roles,
            OwnerProfile ownerProfile = null
        ) : base(id, nameof(User))
        {
            InitializeProperties(auth0Id, firstName, lastName, email, phoneNumber, roles, ownerProfile);
        }

        // Constructor for database
        [JsonConstructor]
        public User(
            Guid id,
            string auth0Id,
            string firstName,
            string lastName,
            string email,
            string phoneNumber,
            List<Role> roles,
            OwnerProfile ownerProfile,
            DateTimeOffset? created,
            DateTimeOffset? modified
        ) : base(id, nameof(User), created, modified)
        {
            InitializeProperties(auth0Id, firstName, lastName, email, phoneNumber, roles, ownerProfile);
        }

        private void InitializeProperties(
            string auth0Id,
            string firstName,
            string lastName,
            string email,
            string phoneNumber,
            List<Role> roles,
            OwnerProfile ownerProfile
        )
        {
            if (string.IsNullOrEmpty(auth0Id))
                throw new ArgumentException("Auth0Id cannot be null.", nameof(auth0Id));

            if (string.IsNullOrEmpty(firstName))
                throw new ArgumentException("Firstname cannot be null.", nameof(firstName));

            if (string.IsNullOrEmpty(lastName))
                throw new ArgumentException("LastName cannot be null.", nameof(lastName));

            if (!Regexes.Email.IsMatch(email))
                throw new ArgumentException("Email is not valid.", nameof(email));

            if (!Regexes.PhoneNumber.IsMatch(phoneNumber))
                throw new ArgumentException("PhoneNumber is not valid.", nameof(phoneNumber));

            var distinctRoles = (roles ?? []).Distinct().ToList();
            if (distinctRoles.Contains(Role.Owner) != (ownerProfile != null))
                throw new ArgumentException("An owner must have an owner profile, and only an owner can have one.", nameof(ownerProfile));

            Auth0Id = auth0Id;
            FirstName = firstName;
            LastName = lastName;
            Email = email;
            PhoneNumber = phoneNumber;
            Roles = distinctRoles;
            OwnerProfile = ownerProfile;
        }
    }
}
