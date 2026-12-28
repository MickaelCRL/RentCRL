import useSWR from "swr";
import { getTenantRentPaymentsAsync } from "./rentServices";
import TenantRentPayment from "../../model/TenantRentPayment";

function useTenantRentPayments(tenantId?: string) {
  const { data, error, isLoading, mutate } = useSWR<TenantRentPayment[]>(
    tenantId ? ["tenant-rent-payments", tenantId] : null,
    ([, id]: [string, string]) => getTenantRentPaymentsAsync(id),
  );

  return {
    payments: data,
    isLoading,
    isError: !!error,
    mutate,
  };
}

export default useTenantRentPayments;
