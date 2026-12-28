import Address from "../model/Address";

export const emptyAddress: Address = {
  line1: "",
  line2: "",
  postalCode: "",
  city: "",
  country: "France",
};

export function isAddressComplete(address: Address) {
  return (
    !!address.line1?.trim() &&
    !!address.postalCode?.trim() &&
    !!address.city?.trim() &&
    !!address.country?.trim()
  );
}

export function formatAddress(address?: Address) {
  if (!address) return "—";
  return [
    address.line1,
    address.line2,
    `${address.postalCode ?? ""} ${address.city ?? ""}`.trim(),
  ]
    .filter(Boolean)
    .join(", ");
}
