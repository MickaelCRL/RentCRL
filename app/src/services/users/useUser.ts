import useSWR from "swr";
import { AxiosError } from "axios";
import { getCurrentUserAsync } from "./userServices";
import User from "../../model/User";

function useUser(email: string) {
  const { data, error, isLoading } = useSWR<User, AxiosError>(
    email ? ["users", email] : null,
    // email stays in the key so the cache is scoped to the signed-in user
    () => getCurrentUserAsync(),
    { shouldRetryOnError: false },
  );

  return {
    user: data,
    isLoading,
    isError: !!error,
    isNotFound: error?.response?.status === 404,
  };
}

export default useUser;
