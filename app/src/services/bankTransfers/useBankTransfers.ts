import useSWR from "swr";
import BankTransfer from "../../model/BankTransfer";
import { getBankTransfersAsync } from "./bankTransferServices";

function useBankTransfers(ownerId?: string) {
  const { data, error, isLoading, mutate } = useSWR<BankTransfer[]>(
    ownerId ? ["bank-transfers", ownerId] : null,
    ([, id]: [string, string]) => getBankTransfersAsync(id),
  );

  return {
    transfers: data,
    isLoading,
    isError: !!error,
    mutate,
  };
}

export default useBankTransfers;
