import useSWR from "swr";
import { AxiosError } from "axios";
import { getUserByEmailAsync } from "./userServices";
import User from "../../model/User";

function useUser(email: string) {
  const { data, error, isLoading } = useSWR<User, AxiosError>(
    email ? ["users", email] : null,
    ([, userEmail]: [string, string]) => getUserByEmailAsync(userEmail),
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
