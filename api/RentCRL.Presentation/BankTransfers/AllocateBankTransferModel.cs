namespace RentCRL.Presentation.BankTransfers
{
    // Rents paid by the transfer, chosen by the owner
    public record AllocateBankTransferModel(List<SelectedRentModel> Rents)
    { }

    public record SelectedRentModel(Guid ContractId, string Period)
    { }
}
