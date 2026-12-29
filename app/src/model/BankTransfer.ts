interface BankTransfer {
  id: string;
  source: "Tenant" | "FamilyAllowanceFund";
  propertyName?: string | null;
  amount: number;
  reference?: string | null;
  senderName?: string | null;
  receivedAt: string;
  // Months paid by this transfer, empty when it could not be matched
  periods: string[];
  needsReview: boolean;
}

export default BankTransfer;
