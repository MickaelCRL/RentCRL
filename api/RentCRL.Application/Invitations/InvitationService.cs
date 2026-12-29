using RentCRL.Domain.Emails;
using RentCRL.Domain.Base;
using RentCRL.Domain.Contracts;
using RentCRL.Domain.Properties;
using RentCRL.Domain.Results;
using RentCRL.Domain.Users;
using System.Net;

namespace RentCRL.Application.Invitations
{
    public class InvitationService : IInvitationService
    {
        private readonly IGuidProvider _guidProvider;
        private readonly IDateTimeProvider _dateTimeProvider;
        private readonly IContractRepository _contractRepository;
        private readonly IPropertyRepository _propertyRepository;
        private readonly IOwnerRepository _ownerRepository;
        private readonly ITenantRepository _tenantRepository;
        private readonly IEmailService _emailService;
        private readonly InvitationSettings _invitationSettings;

        public InvitationService(
            IGuidProvider guidProvider,
            IDateTimeProvider dateTimeProvider,
            IContractRepository contractRepository,
            IPropertyRepository propertyRepository,
            IOwnerRepository ownerRepository,
            ITenantRepository tenantRepository,
            IEmailService emailService,
            InvitationSettings invitationSettings
        )
        {
            _guidProvider = guidProvider;
            _dateTimeProvider = dateTimeProvider;
            _contractRepository = contractRepository;
            _propertyRepository = propertyRepository;
            _ownerRepository = ownerRepository;
            _tenantRepository = tenantRepository;
            _emailService = emailService;
            _invitationSettings = invitationSettings;
        }

        public async Task<Result> SendTenantInvitationAsync(Guid ownerId, Guid contractId)
        {
            var contract = await _contractRepository.GetByIdAsync(contractId);
            if (contract == null)
                return Result.Failure(ContractErrors.CouldNotFoundContractById);

            if (contract.OwnerId != ownerId)
                return Result.Failure(ContractErrors.ContractDoesNotBelongToOwner);

            if (contract.TenantId.HasValue)
                return Result.Failure(ContractErrors.TenantAlreadyAssigned);

            var owner = await _ownerRepository.GetByIdAsync(ownerId);
            if (owner == null)
                return Result.Failure(UserErrors.CouldNotFindUserWithId);

            var property = await _propertyRepository.GetByIdAsync(contract.PropertyId);
            if (property == null)
                return Result.Failure(PropertyErrors.CouldNotFoundPropertyById);

            var message = BuildInvitationEmail(contract, property, owner);
            return await _emailService.SendEmailAsync(message);
        }

        public async Task<Result<TenantInvitation>> GetTenantInvitationAsync(Guid contractId, string email)
        {
            var contract = await _contractRepository.GetByIdAsync(contractId);
            if (contract == null)
                return ContractErrors.CouldNotFoundContractById;

            if (!IsInvitationAddressedTo(contract, email))
                return ContractErrors.InvitationEmailMismatch;

            var property = await _propertyRepository.GetByIdAsync(contract.PropertyId);
            if (property == null)
                return PropertyErrors.CouldNotFoundPropertyById;

            var owner = await _ownerRepository.GetByIdAsync(contract.OwnerId);
            if (owner == null)
                return UserErrors.CouldNotFindUserWithId;

            var tenant = await _tenantRepository.GetByEmailAsync(email);

            return new TenantInvitation(
                contract.Id,
                property.Name,
                owner.FullName,
                contract.TenantEmail,
                contract.Rent,
                contract.StartDate,
                IsAccepted: contract.TenantId.HasValue,
                RequiresProfile: tenant == null
            );
        }

        public async Task<Result<Tenant>> AcceptTenantInvitationAsync(
            Guid contractId,
            string auth0Id,
            string email,
            string firstName,
            string lastName,
            string phoneNumber
        )
        {
            var contract = await _contractRepository.GetByIdAsync(contractId);
            if (contract == null)
                return ContractErrors.CouldNotFoundContractById;

            if (!IsInvitationAddressedTo(contract, email))
                return ContractErrors.InvitationEmailMismatch;

            var owner = await _ownerRepository.GetByEmailAsync(email);
            if (owner != null)
                return UserErrors.EmailAlreadyUsedByOwner;

            var tenant = await _tenantRepository.GetByEmailAsync(email);

            if (contract.TenantId.HasValue)
            {
                // Idempotent: accepting twice with the same account is a success
                if (tenant != null && contract.TenantId == tenant.Id)
                    return tenant;

                return ContractErrors.TenantAlreadyAssigned;
            }

            if (tenant == null)
            {
                if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName) || string.IsNullOrWhiteSpace(phoneNumber))
                    return UserErrors.TenantProfileRequired;

                var newTenant = new Tenant(_guidProvider.NewGuid(), auth0Id, firstName.Trim(), lastName.Trim(), email, phoneNumber);
                tenant = await _tenantRepository.AddAsync(newTenant);
            }

            await _contractRepository.AssignTenantAsync(contract.Id, tenant.Id);

            // The invitation cannot be accepted without the terms, which include electronic receipts
            await _contractRepository.AcceptElectronicReceiptAsync(contract.Id, _dateTimeProvider.UtcNow);

            return tenant;
        }

        private static bool IsInvitationAddressedTo(Contract contract, string email)
        {
            return !string.IsNullOrWhiteSpace(email)
                && string.Equals(contract.TenantEmail, email, StringComparison.OrdinalIgnoreCase);
        }

        private EmailMessage BuildInvitationEmail(Contract contract, Property property, Owner owner)
        {
            var invitationLink = $"{_invitationSettings.AppBaseUrl.TrimEnd('/')}/invite?contractId={contract.Id}";
            var ownerName = WebUtility.HtmlEncode(owner.FullName);
            var propertyName = WebUtility.HtmlEncode(property.Name);
            var link = WebUtility.HtmlEncode(invitationLink);

            var subject = $"{owner.FullName} vous invite à rejoindre RentCRL";

            var htmlContent = $"""
                <div style="font-family:Segoe UI,Roboto,Arial,sans-serif;max-width:560px;margin:0 auto;color:#201F1E">
                  <h2 style="color:#1A237E;font-weight:600">Invitation à rejoindre RentCRL</h2>
                  <p>Bonjour,</p>
                  <p><strong>{ownerName}</strong> vous invite à accéder à votre bail pour le logement <strong>{propertyName}</strong> sur RentCRL.</p>
                  <p>Vous pourrez y consulter votre contrat et télécharger vos quittances de loyer.</p>
                  <p style="margin:32px 0">
                    <a href="{link}" style="background:#283593;color:#ffffff;padding:12px 24px;border-radius:4px;text-decoration:none;font-weight:600">Accepter l'invitation</a>
                  </p>
                  <p style="color:#605E5C;font-size:13px">Créez votre compte avec l'adresse <strong>{WebUtility.HtmlEncode(contract.TenantEmail)}</strong> pour que votre bail soit automatiquement rattaché.</p>
                  <p style="color:#605E5C;font-size:13px">Si le bouton ne fonctionne pas, copiez ce lien : <br/>{link}</p>
                </div>
                """;

            return new EmailMessage(contract.TenantEmail, contract.TenantEmail, subject, htmlContent);
        }
    }
}
