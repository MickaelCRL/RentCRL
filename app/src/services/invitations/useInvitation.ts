import useSWR from "swr";
import { AxiosError } from "axios";
import { getInvitationAsync } from "./invitationServices";
import Invitation from "../../model/Invitation";

function useInvitation(contractId?: string) {
  const { data, error, isLoading, mutate } = useSWR<Invitation, AxiosError>(
    contractId ? ["invitations", contractId] : null,
    ([, id]: [string, string]) => getInvitationAsync(id),
    { shouldRetryOnError: false, revalidateOnFocus: false },
  );

  return {
    invitation: data,
    isLoading,
    errorStatus: error?.response?.status,
    isError: !!error,
    mutate,
  };
}

export default useInvitation;
