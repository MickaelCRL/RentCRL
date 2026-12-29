import api from "../../api";
import BankTransfer from "../../model/BankTransfer";

export async function getBankTransfersAsync(
  ownerId: string,
): Promise<BankTransfer[]> {
  const response = await api.get<BankTransfer[]>(
    `/owners/${ownerId}/bank-transfers`,
  );
  return response.data;
}

export interface SelectedRent {
  contractId: string;
  period: string;
}

export async function allocateBankTransferAsync(
  ownerId: string,
  bankTransferId: string,
  rents: SelectedRent[],
) {
  await api.post(
    `/owners/${ownerId}/bank-transfers/${bankTransferId}/allocate`,
    { rents },
  );
}

export async function reviewBankTransferAsync(
  ownerId: string,
  bankTransferId: string,
) {
  await api.post(`/owners/${ownerId}/bank-transfers/${bankTransferId}/review`);
}
