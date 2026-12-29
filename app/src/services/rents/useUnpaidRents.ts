import useSWR from "swr";
import { getOwnerUnpaidRentsAsync } from "./rentServices";
import RentLine from "../../model/RentLine";

// Every month still to pay, past months included
function useUnpaidRents(ownerId?: string) {
  const { data, error, isLoading, mutate } = useSWR<RentLine[]>(
    ownerId ? ["unpaid-rents", ownerId] : null,
    ([, id]: [string, string]) => getOwnerUnpaidRentsAsync(id),
  );

  return {
    unpaidRents: data,
    isLoading,
    isError: !!error,
    mutate,
  };
}

export default useUnpaidRents;
