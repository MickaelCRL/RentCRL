import useSWR from "swr";
import { getTenantContractsAsync } from "./contractServices";
import TenantContract from "../../model/TenantContract";

function useTenantContracts(tenantId?: string) {
  const { data, error, isLoading, mutate } = useSWR<TenantContract[]>(
    tenantId ? ["tenant-contracts", tenantId] : null,
    ([, id]: [string, string]) => getTenantContractsAsync(id),
  );

  return {
    contracts: data,
    isLoading,
    isError: !!error,
    mutate,
  };
}

export default useTenantContracts;
