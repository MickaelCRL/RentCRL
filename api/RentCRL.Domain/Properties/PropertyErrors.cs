using RentCRL.Domain.Results;

namespace RentCRL.Domain.Properties
{
    public class PropertyErrors
    {
        public static readonly Error CouldNotFoundPropertyById =
            new("CouldNotFoundPropertyById", "Could not find property by id");

        public static readonly Error PropertyHasContracts =
            new("PropertyHasContracts", "Property has contracts and cannot be deleted");
    }
}
