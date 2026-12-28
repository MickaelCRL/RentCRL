import useSWR from "swr";
import Owner from "../../model/Owner";
import { getOwnerByIdAsync } from "./ownerServices";

// Full owner profile, including the legal address that /users does not return
function useOwner(ownerId?: string) {
  const { data, error, isLoading, mutate } = useSWR<Owner>(
    ownerId ? ["owner", ownerId] : null,
    ([, id]: [string, string]) => getOwnerByIdAsync(id),
  );

  return {
    owner: data,
    isLoading,
    isError: !!error,
    mutate,
  };
}

export default useOwner;
