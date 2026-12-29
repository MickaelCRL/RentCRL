namespace RentCRL.Domain.RentPayments
{
    public enum RentStatus
    {
        Pending,
        Late,
        // The tenant has paid their share, the housing aid has not arrived yet
        WaitingForHousingAid,
        Paid
    }
}
