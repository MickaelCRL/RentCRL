import { AxiosError } from "axios";
import { toDateInputValue } from "./format";

interface LeaseDates {
  startDate?: string | null;
  endDate?: string | null;
}

export function getDay(date?: string | null) {
  return date?.slice(0, 10) ?? "";
}

export function hasEnded(lease: LeaseDates, today = toDateInputValue()) {
  return !!lease.endDate && getDay(lease.endDate) < today;
}

// A lease is current from its first to its last day, whether or not the tenant
// has accepted the invitation: the property is occupied either way
export function isCurrent(lease: LeaseDates, today = toDateInputValue()) {
  return getDay(lease.startDate) <= today && !hasEnded(lease, today);
}

const conflictMessages: Record<string, string> = {
  TenantAlreadyAssigned:
    "Le locataire a déjà accepté l'invitation : son email ne peut plus être modifié.",
  OwnerCannotBeTenant:
    "Cette adresse est la vôtre : indiquez celle de votre locataire.",
  EndDateBeforeStartDate: "La fin du bail doit être après le début.",
  ContractHasRentPaymentsAfterEndDate:
    "Un loyer déjà marqué payé couvre des jours après cette date. Annulez ce paiement dans Loyers, puis réessayez : le montant sera recalculé au prorata.",
  ContractHasBankTransfers:
    "Ce bail a déjà reçu des virements : il ne peut pas être supprimé. Mettez-y fin pour conserver l'historique.",
  ContractHasRentPayments:
    "Ce bail a des loyers encaissés : il ne peut pas être supprimé. Mettez-y fin pour conserver l'historique et les quittances.",
};

export function getContractErrorMessage(error: unknown, fallback: string) {
  const code = (error as AxiosError<{ code?: string }>).response?.data?.code;
  return (code && conflictMessages[code]) || fallback;
}
