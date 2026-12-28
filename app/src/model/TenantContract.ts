import Address from "./Address";

// Lease as seen by the tenant: contract, property and owner details in one payload
interface TenantContract {
  contractId: string;
  rent: number;
  charges: number;
  deposit: number;
  familyAllowanceFundAmount: number;
  startDate: string;
  endDate?: string | null;
  propertyName: string;
  propertyAddress: Address;
  ownerFirstName: string;
  ownerLastName: string;
  ownerEmail: string;
  ownerPhoneNumber: string;
  ownerAddress: Address;
}

export default TenantContract;
