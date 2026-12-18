import useSWR from "swr";
import { getContractsByOwnerIdAsync } from "./contractServices";
import Contract from "../../model/Contract";

function useContracts(ownerId?: string) {
  const { data, error, isLoading, mutate } = useSWR<Contract[]>(
    ownerId ? ["contracts", ownerId] : null,
    ([, id]: [string, string]) => getContractsByOwnerIdAsync(id),
    {
      onErrorRetry: (_error, _key, _config, revalidate, { retryCount }) => {
        if (retryCount >= 10) return;
        setTimeout(() => revalidate({ retryCount }), 5000);
      },
    },
  );

  return {
    contracts: data,
    isLoading,
    isError: !!error,
    mutate,
  };
}

export default useContracts;
