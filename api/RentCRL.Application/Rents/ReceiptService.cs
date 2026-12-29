using RentCRL.Domain.Base;
using RentCRL.Domain.Contracts;
using RentCRL.Domain.Emails;
using RentCRL.Domain.Properties;
using RentCRL.Domain.RentPayments;
using RentCRL.Domain.Results;
using RentCRL.Domain.Users;
using System.Globalization;
using System.Net;

namespace RentCRL.Application.Rents
{
    // Rent receipt (quittance de loyer): delivered free of charge to the tenant (article 21 of French law no. 89-462)
    public class ReceiptService : IReceiptService
    {
        private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

        private readonly IDateTimeProvider _dateTimeProvider;
        private readonly IRentPaymentRepository _rentPaymentRepository;
        private readonly IOwnerRepository _ownerRepository;
        private readonly ITenantRepository _tenantRepository;
        private readonly IPropertyRepository _propertyRepository;
        private readonly IContractRepository _contractRepository;
        private readonly IReceiptGenerator _receiptGenerator;
        private readonly IEmailService _emailService;

        public ReceiptService(
            IDateTimeProvider dateTimeProvider,
            IRentPaymentRepository rentPaymentRepository,
            IOwnerRepository ownerRepository,
            ITenantRepository tenantRepository,
            IPropertyRepository propertyRepository,
            IContractRepository contractRepository,
            IReceiptGenerator receiptGenerator,
            IEmailService emailService
        )
        {
            _dateTimeProvider = dateTimeProvider;
            _rentPaymentRepository = rentPaymentRepository;
            _ownerRepository = ownerRepository;
            _tenantRepository = tenantRepository;
            _propertyRepository = propertyRepository;
            _contractRepository = contractRepository;
            _receiptGenerator = receiptGenerator;
            _emailService = emailService;
        }

        public async Task<Result<ReceiptFile>> GetOwnerReceiptAsync(Guid ownerId, Guid rentPaymentId)
        {
            var rentPayment = await _rentPaymentRepository.GetByIdAsync(rentPaymentId);
            if (rentPayment == null)
                return RentPaymentErrors.CouldNotFoundRentPaymentById;

            if (rentPayment.OwnerId != ownerId)
                return RentPaymentErrors.RentPaymentDoesNotBelongToUser;

            return await BuildReceiptFileAsync(rentPayment);
        }

        public async Task<Result<ReceiptFile>> GetTenantReceiptAsync(Guid tenantId, Guid rentPaymentId)
        {
            var rentPayment = await _rentPaymentRepository.GetByIdAsync(rentPaymentId);
            if (rentPayment == null)
                return RentPaymentErrors.CouldNotFoundRentPaymentById;

            if (rentPayment.TenantId != tenantId)
                return RentPaymentErrors.RentPaymentDoesNotBelongToUser;

            var receiptResult = await BuildReceiptFileAsync(rentPayment);
            if (receiptResult.IsSuccess)
                await MarkAsDeliveredAsync(rentPayment);

            return receiptResult;
        }

        public async Task<Result> SendReceiptAsync(Guid ownerId, Guid rentPaymentId)
        {
            var rentPayment = await _rentPaymentRepository.GetByIdAsync(rentPaymentId);
            if (rentPayment == null)
                return Result.Failure(RentPaymentErrors.CouldNotFoundRentPaymentById);

            if (rentPayment.OwnerId != ownerId)
                return Result.Failure(RentPaymentErrors.RentPaymentDoesNotBelongToUser);

            // Without the agreement of the tenant, the owner hands over the receipt on paper
            var contract = await _contractRepository.GetByIdAsync(rentPayment.ContractId);
            if (contract?.ElectronicReceiptAcceptedAt == null)
                return Result.Failure(RentPaymentErrors.ElectronicReceiptNotAccepted);

            var tenant = await _tenantRepository.GetByIdAsync(rentPayment.TenantId);
            if (tenant == null)
                return Result.Failure(UserErrors.CouldNotFindUserWithId);

            var receiptResult = await BuildReceiptFileAsync(rentPayment);
            if (!receiptResult.IsSuccess)
                return Result.Failure(receiptResult.Error);

            var message = BuildReceiptEmail(rentPayment, tenant, receiptResult.Value);
            var emailResult = await _emailService.SendEmailAsync(message);
            if (emailResult.IsSuccess)
            {
                await MarkAsDeliveredAsync(rentPayment);
                await _rentPaymentRepository.MarkReceiptAsEmailedAsync(rentPayment.Id, _dateTimeProvider.UtcNow);
            }

            return emailResult;
        }

        private async Task MarkAsDeliveredAsync(RentPayment rentPayment)
        {
            if (!rentPayment.ReceiptDeliveredAt.HasValue)
                await _rentPaymentRepository.MarkReceiptAsDeliveredAsync(rentPayment.Id, _dateTimeProvider.UtcNow);
        }

        private async Task<Result<ReceiptFile>> BuildReceiptFileAsync(RentPayment rentPayment)
        {
            var owner = await _ownerRepository.GetByIdAsync(rentPayment.OwnerId);
            if (owner == null)
                return UserErrors.CouldNotFindUserWithId;

            var tenant = await _tenantRepository.GetByIdAsync(rentPayment.TenantId);
            if (tenant == null)
                return UserErrors.CouldNotFindUserWithId;

            var property = await _propertyRepository.GetByIdAsync(rentPayment.PropertyId);
            if (property == null)
                return PropertyErrors.CouldNotFoundPropertyById;

            var receipt = new RentReceipt(
                owner.FullName,
                owner.Address,
                $"{tenant.FirstName} {tenant.LastName}",
                property.Name,
                property.Address,
                DateOnly.FromDateTime(rentPayment.OccupancyStart.Date),
                DateOnly.FromDateTime(rentPayment.OccupancyEnd.Date),
                rentPayment.Rent,
                rentPayment.Charges,
                rentPayment.FamilyAllowanceFundAmount,
                FrenchCalendar.ToFrenchDate(rentPayment.PaidAt),
                FrenchCalendar.Today(_dateTimeProvider),
                owner.CompanyName == null ? null : $"{owner.FirstName} {owner.LastName}",
                owner.Siren,
                owner.TradeRegisterCity
            );

            var content = _receiptGenerator.GenerateReceipt(receipt);
            return new ReceiptFile($"quittance-loyer-{rentPayment.Period}.pdf", content);
        }

        private static EmailMessage BuildReceiptEmail(RentPayment rentPayment, Tenant tenant, ReceiptFile receiptFile)
        {
            RentPeriod.TryParse(rentPayment.Period, out var period);
            var monthLabel = period.FirstDay.ToString("MMMM yyyy", French);
            var tenantName = WebUtility.HtmlEncode($"{tenant.FirstName} {tenant.LastName}");

            var subject = $"Votre quittance de loyer – {monthLabel}";
            var htmlContent = $"""
                <div style="font-family:Segoe UI,Roboto,Arial,sans-serif;max-width:560px;margin:0 auto;color:#201F1E">
                  <h2 style="color:#1A237E;font-weight:600">Quittance de loyer</h2>
                  <p>Bonjour {tenantName},</p>
                  <p>Vous trouverez en pièce jointe votre quittance de loyer pour <strong>{monthLabel}</strong>.</p>
                  <p>Vous pouvez aussi retrouver toutes vos quittances dans votre espace RentCRL.</p>
                </div>
                """;

            return new EmailMessage(
                tenant.Email,
                $"{tenant.FirstName} {tenant.LastName}",
                subject,
                htmlContent,
                [new EmailAttachment(receiptFile.FileName, receiptFile.Content)]
            );
        }
    }
}
