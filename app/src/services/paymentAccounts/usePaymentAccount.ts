import useSWR from "swr";
import PaymentAccount from "../../model/PaymentAccount";
import { getPaymentAccountAsync } from "./paymentAccountServices";

function usePaymentAccount(ownerId?: string) {
  const { data, error, isLoading, mutate } = useSWR<PaymentAccount>(
    ownerId ? ["payment-account", ownerId] : null,
    ([, id]: [string, string]) => getPaymentAccountAsync(id),
  );

  return {
    paymentAccount: data,
    isLoading,
    isError: !!error,
    mutate,
  };
}

export default usePaymentAccount;
