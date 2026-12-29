import Contract from "../../model/Contract";
import api from "../../api";
import TenantContract from "../../model/TenantContract";

export async function createContractAsync(ownerId: string, contract: Contract) {
  const response = await api.post(`/owners/${ownerId}/contracts`, contract);
  return response.data;
}

export async function getContractsByOwnerIdAsync(ownerId?: string) {
  const response = await api.get(`/owners/${ownerId}/contracts`);
  return response.data;
}

export type UpdateContractRequest = Pick<
  Contract,
  | "tenantEmail"
  | "rent"
  | "charges"
  | "deposit"
  | "familyAllowanceFundAmount"
  | "endDate"
  | "note"
>;

// Property and start date define the lease: the API does not accept them here
export async function updateContractAsync(
  ownerId: string,
  contractId: string,
  request: UpdateContractRequest,
): Promise<Contract> {
  const response = await api.patch<Contract>(
    `/owners/${ownerId}/contracts/${contractId}`,
    request,
  );
  return response.data;
}

export async function deleteContractByIdAsync(
  ownerId: string,
  contractId: string,
) {
  const response = await api.delete(
    `/owners/${ownerId}/contracts/${contractId}`,
  );
  return response.data;
}

export async function inviteTenantAsync(ownerId: string, contractId: string) {
  await api.post(`/owners/${ownerId}/contracts/${contractId}/invite`);
}

export async function getContractByIdAsync(
  ownerId: string,
  contractId: string,
) {
  const response = await api.get(`/owners/${ownerId}/contracts/${contractId}`);
  return response.data;
}

export async function getTenantContractsAsync(
  tenantId: string,
): Promise<TenantContract[]> {
  const response = await api.get<TenantContract[]>(
    `/tenants/${tenantId}/contracts`,
  );
  return response.data;
}

export async function acceptTermsAsync(tenantId: string, contractId: string) {
  await api.post(`/tenants/${tenantId}/contracts/${contractId}/accept-terms`);
}
