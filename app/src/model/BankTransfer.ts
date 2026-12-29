interface BankTransfer {
  id: string;
  source: "Tenant" | "FamilyAllowanceFund";
  // Empty for the family allowance fund
  contractId?: string | null;
  propertyName?: string | null;
  amount: number;
  reference?: string | null;
  senderName?: string | null;
  receivedAt: string;
  // Months paid by this transfer, empty when it could not be matched
  periods: string[];
  // Money above the rents it pays
  unallocatedAmount: number;
  needsReview: boolean;
}

export default BankTransfer;
