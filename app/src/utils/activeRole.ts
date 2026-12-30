import { Role } from "../model/User";

// Space (owner or tenant) shown to a user who has both, remembered on this browser
const STORAGE_KEY = "rentcrl.activeRole";

export function getSavedRole(): Role | undefined {
  try {
    return (localStorage.getItem(STORAGE_KEY) as Role | null) ?? undefined;
  } catch {
    return undefined;
  }
}

export function saveRole(role: Role) {
  try {
    localStorage.setItem(STORAGE_KEY, role);
  } catch {
    // Storage unavailable (private mode): the choice lasts until the page is reloaded
  }
}

export function resolveActiveRole(roles: Role[] = [], preferred?: Role) {
  return preferred && roles.includes(preferred) ? preferred : roles[0];
}
