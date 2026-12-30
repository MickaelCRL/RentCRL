import api from "../../api";
import Invitation, { AcceptInvitationRequest } from "../../model/Invitation";
import Tenant from "../../model/Tenant";

export async function getInvitationAsync(
  contractId: string,
): Promise<Invitation> {
  const response = await api.get<Invitation>(`/invitations/${contractId}`);
  return response.data;
}

export async function getPendingInvitationsAsync(): Promise<Invitation[]> {
  const response = await api.get<Invitation[]>("/invitations");
  return response.data;
}

export async function acceptInvitationAsync(
  contractId: string,
  request: AcceptInvitationRequest,
): Promise<Tenant> {
  const response = await api.post<Tenant>(
    `/invitations/${contractId}/accept`,
    request,
  );
  return response.data;
}
