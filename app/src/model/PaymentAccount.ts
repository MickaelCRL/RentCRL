import VirtualIban from "./VirtualIban";

export type PaymentAccountStatus =
  "NotCreated" | "Incomplete" | "InReview" | "Active";

export interface ContractIban {
  contractId: string;
  propertyName: string;
  tenantEmail: string;
  virtualIban: VirtualIban;
}

// IBANs are only issued once the account is active
interface PaymentAccount {
  status: PaymentAccountStatus;
  familyAllowanceFundIban?: VirtualIban | null;
  contractIbans: ContractIban[];
}

export default PaymentAccount;
