// Keeps the invitation link across the Auth0 round trip. When Auth0 denies the
// login (e.g. email not verified yet), appState.returnTo is lost: this lets the
// home page send the tenant back to /invite on the next successful login.

const STORAGE_KEY = "rentcrl.pendingInvitation";
const MAX_AGE_MS = 7 * 24 * 60 * 60 * 1000;

interface PendingInvitation {
  contractId: string;
  savedAt: number;
}

export function savePendingInvitation(contractId: string) {
  try {
    const value: PendingInvitation = { contractId, savedAt: Date.now() };
    localStorage.setItem(STORAGE_KEY, JSON.stringify(value));
  } catch {
    // Storage unavailable (private mode): the tenant will reopen the email link
  }
}

export function getPendingInvitation(): string | undefined {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) return undefined;

    const value = JSON.parse(raw) as PendingInvitation;
    if (!value.contractId || Date.now() - value.savedAt > MAX_AGE_MS) {
      localStorage.removeItem(STORAGE_KEY);
      return undefined;
    }

    return value.contractId;
  } catch {
    return undefined;
  }
}

export function clearPendingInvitation() {
  try {
    localStorage.removeItem(STORAGE_KEY);
  } catch {
    // Nothing to clean up
  }
}
