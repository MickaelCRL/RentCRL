import useSWR from "swr";
import { getPendingInvitationsAsync } from "./invitationServices";
import Invitation from "../../model/Invitation";

// Invitations sent to the email of the signed-in user and not accepted yet
function usePendingInvitations(userId?: string) {
  const { data, isLoading } = useSWR<Invitation[]>(
    userId ? ["pending-invitations", userId] : null,
    () => getPendingInvitationsAsync(),
  );

  return {
    invitations: data ?? [],
    isLoading,
  };
}

export default usePendingInvitations;
