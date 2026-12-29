import User from "./User";
import Address from "./Address";

interface Owner extends User {
  entityType?: "Owner";
  address?: Address;
  // Only for owners renting through a company (SCI, SARL...)
  companyName?: string | null;
  siren?: string | null;
  // City of the trade register (RCS), as written on the Kbis
  tradeRegisterCity?: string | null;
  hasPaymentAccount?: boolean;
  // The IBANs given to the tenants carry the company or person name
  isLegalIdentityLocked?: boolean;
}

export default Owner;
