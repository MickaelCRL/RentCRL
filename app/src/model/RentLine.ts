export type RentStatus = "Pending" | "Late" | "Paid";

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
}

export default RentLine;
