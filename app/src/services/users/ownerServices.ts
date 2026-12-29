import Owner from "../../model/Owner";
import api from "../../api";

export async function createOwnerAsync(owner: Owner) {
  const response = await api.post("/owners", owner);
  return response.data;
}

export async function getOwnerByIdAsync(ownerId: string): Promise<Owner> {
  const response = await api.get<Owner>(`/owners/${ownerId}`);
  return response.data;
}

export async function updateOwnerAsync(
  ownerId: string,
  profile: Pick<
    Owner,
    | "firstName"
    | "lastName"
    | "phoneNumber"
    | "address"
    | "companyName"
    | "siren"
    | "tradeRegisterCity"
  >,
): Promise<Owner> {
  const response = await api.patch<Owner>(`/owners/${ownerId}`, profile);
  return response.data;
}
