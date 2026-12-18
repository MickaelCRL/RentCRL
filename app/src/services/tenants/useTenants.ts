import useSWR from "swr";
import { getTenantsByOwnerIdAsync } from "./tenantServices";
import Tenant from "../../model/Tenant";

function useTenants(ownerId?: string) {
  const { data, error, isLoading } = useSWR<Tenant[]>(
    ownerId ? ["tenants", ownerId] : null,
    ([, id]: [string, string]) => getTenantsByOwnerIdAsync(id),
  );

  return {
    tenants: data,
    isLoading,
    isError: !!error,
  };
}

export default useTenants;
