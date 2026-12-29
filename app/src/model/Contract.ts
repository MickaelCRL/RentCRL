interface Contract {
  id?: string;
  propertyId?: string;
  tenantId?: string;
  tenantEmail?: string;
  // Monthly rent excluding charges
  rent?: number;
  // Monthly advance payment for service charges, adjusted yearly against actual costs
  charges?: number;
  deposit?: number;
  familyAllowanceFundAmount?: number;
  // First month (yyyy-MM) of the current amounts, empty when they never changed
  amountsApplyFrom?: string | null;
  startDate?: string;
  endDate?: string;
  note?: string;
}

export default Contract;
