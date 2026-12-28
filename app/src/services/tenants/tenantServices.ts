import api from "../../api";
import Tenant from "../../model/Tenant";

// Tenants who accepted an invitation on one of the owner's contracts
export async function getTenantsByOwnerIdAsync(
  ownerId: string,
): Promise<Tenant[]> {
  const response = await api.get<Tenant[]>(`/owners/${ownerId}/tenants`);
  return response.data;
}

export async function updateTenantAsync(
  tenantId: string,
  profile: Pick<Tenant, "firstName" | "lastName" | "phoneNumber">,
): Promise<Tenant> {
  const response = await api.patch<Tenant>(`/tenants/${tenantId}`, profile);
  return response.data;
}
