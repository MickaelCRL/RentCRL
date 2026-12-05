interface Invitation {
  contractId: string;
  propertyName: string;
  ownerFirstName: string;
  ownerLastName: string;
  tenantEmail: string;
  rent: number;
  startDate: string;
  isAccepted: boolean;
  requiresProfile: boolean;
}

export interface AcceptInvitationRequest {
  firstName?: string;
  lastName?: string;
  phoneNumber?: string;
}

export default Invitation;
