import Address from "./Address";
import VirtualIban from "./VirtualIban";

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
  ownerFullName: string;
  ownerEmail: string;
  ownerPhoneNumber: string;
  ownerAddress: Address;
  // Where to pay the rent, once the owner has activated automatic collection
  virtualIban?: VirtualIban | null;
  // Date the tenant accepted the terms of use, which include electronic receipts
  electronicReceiptAcceptedAt?: string | null;
}

export default TenantContract;
