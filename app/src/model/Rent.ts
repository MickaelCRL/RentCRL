// Amounts of a lease from a given month, until the next rent
interface Rent {
  id: string;
  // First month (yyyy-MM)
  effectiveFrom: string;
  amount: number;
  charges: number;
  familyAllowanceFundAmount: number;
  reason: "Initial" | "Revision" | "HousingAidChange" | "Correction";
  status: "Upcoming" | "Current" | "Past";
}

export default Rent;
