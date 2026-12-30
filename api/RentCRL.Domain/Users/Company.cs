namespace RentCRL.Domain.Users
{
    // Company renting out the properties (SCI, SARL...)
    public record Company
    {
        public string Name { get; }
        public string Siren { get; }
        // City of the trade register (RCS) the company is registered in, as written on its Kbis
        public string TradeRegisterCity { get; }

        public Company(string name, string siren, string tradeRegisterCity = null)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Name cannot be null or empty.", nameof(name));

            if (string.IsNullOrWhiteSpace(siren) || !Regexes.Siren.IsMatch(siren))
                throw new ArgumentException("Siren is not valid.", nameof(siren));

            Name = name;
            Siren = siren;
            TradeRegisterCity = tradeRegisterCity;
        }
    }
}
