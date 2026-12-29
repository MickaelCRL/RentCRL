export type RentStatus = "Pending" | "Late" | "WaitingForHousingAid" | "Paid";

// One row of the owner's monthly rent table
interface RentLine {
  contractId: string;
  propertyId: string;
  propertyName: string;
  tenantId: string;
  tenantFirstName: string;
  tenantLastName: string;
  period: string;
  occupancyStart: string;
  occupancyEnd: string;
  rent: number;
  charges: number;
  familyAllowanceFundAmount: number;
  total: number;
  tenantAmount: number;
  status: RentStatus;
  rentPaymentId?: string | null;
  paidAt?: string | null;
  // Already received by bank transfer, while the rent is not fully paid
  receivedTenantAmount: number;
  receivedHousingAid: number;
  // First time the tenant got the receipt, by email or by downloading it
  receiptDeliveredAt?: string | null;
  // Last time the receipt was emailed to the tenant
  receiptEmailedAt?: string | null;
  // Only an entry mistake can be cancelled: no bank transfer, receipt not delivered
  canBeCancelled: boolean;
  // Until the tenant accepts the terms of use, the receipt is handed over on paper
  isElectronicReceiptAccepted: boolean;
}

export default RentLine;
