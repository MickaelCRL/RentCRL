import useSWR from "swr";
import { getPropertiesByOwnerIdAsync } from "./propertyServices";
import Property from "../../model/Property";

function useProperties(ownerId?: string) {
  const { data, error, isLoading, mutate } = useSWR<Property[]>(
    ownerId ? ["properties", ownerId] : null,
    ([, id]: [string, string]) => getPropertiesByOwnerIdAsync(id),
    {
      onErrorRetry: (_error, _key, _config, revalidate, { retryCount }) => {
        if (retryCount >= 10) return;
        setTimeout(() => revalidate({ retryCount }), 5000);
      },
    },
  );

  return {
    properties: data,
    isLoading,
    isError: !!error,
    mutate,
  };
}

export default useProperties;
