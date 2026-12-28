import useSWR from "swr";
import { getOwnerRentsAsync } from "./rentServices";
import RentLine from "../../model/RentLine";

function useOwnerRents(ownerId: string | undefined, period: string) {
  const { data, error, isLoading, mutate } = useSWR<RentLine[]>(
    ownerId ? ["rents", ownerId, period] : null,
    ([, id, month]: [string, string, string]) => getOwnerRentsAsync(id, month),
  );

  return {
    rents: data,
    isLoading,
    isError: !!error,
    mutate,
  };
}

export default useOwnerRents;
