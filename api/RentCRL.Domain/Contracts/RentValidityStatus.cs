namespace RentCRL.Domain.Contracts
{
    // Computed from the month a rent applies from, never stored: a stored status would be wrong as soon as a month passes
    public enum RentValidityStatus
    {
        Upcoming,
        Current,
        Past
    }
}
