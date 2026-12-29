interface Invitation {
  contractId: string;
  propertyName: string;
  ownerFullName: string;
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
  hasAcceptedTerms: boolean;
}

export default Invitation;
