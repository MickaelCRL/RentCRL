interface TenantRentPayment {
  rentPaymentId: string;
  period: string;
  propertyName: string;
  rent: number;
  charges: number;
  familyAllowanceFundAmount: number;
  total: number;
  tenantAmount: number;
  paidAt: string;
}

export default TenantRentPayment;
