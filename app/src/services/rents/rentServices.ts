import api from "../../api";
import RentLine from "../../model/RentLine";
import TenantRentPayment from "../../model/TenantRentPayment";
import { saveFile } from "../../utils/download";

export interface RecordRentPaymentRequest {
  period: string;
  paidAt: string;
  familyAllowanceFundAmount?: number;
}

export async function getOwnerRentsAsync(
  ownerId: string,
  period: string,
): Promise<RentLine[]> {
  const response = await api.get<RentLine[]>(`/owners/${ownerId}/rents`, {
    params: { period },
  });
  return response.data;
}

export async function getOwnerUnpaidRentsAsync(
  ownerId: string,
): Promise<RentLine[]> {
  const response = await api.get<RentLine[]>(`/owners/${ownerId}/rents/unpaid`);
  return response.data;
}

export async function recordRentPaymentAsync(
  ownerId: string,
  contractId: string,
  request: RecordRentPaymentRequest,
) {
  const response = await api.post(
    `/owners/${ownerId}/contracts/${contractId}/rent-payments`,
    request,
  );
  return response.data;
}

export async function deleteRentPaymentAsync(
  ownerId: string,
  rentPaymentId: string,
) {
  await api.delete(`/owners/${ownerId}/rent-payments/${rentPaymentId}`);
}

export async function sendReceiptAsync(ownerId: string, rentPaymentId: string) {
  await api.post(
    `/owners/${ownerId}/rent-payments/${rentPaymentId}/receipt/send`,
  );
}

export async function downloadOwnerReceiptAsync(
  ownerId: string,
  rentPaymentId: string,
  period: string,
) {
  const response = await api.get<Blob>(
    `/owners/${ownerId}/rent-payments/${rentPaymentId}/receipt`,
    { responseType: "blob" },
  );
  saveFile(response.data, `quittance-loyer-${period}.pdf`);
}

export async function getTenantRentPaymentsAsync(
  tenantId: string,
): Promise<TenantRentPayment[]> {
  const response = await api.get<TenantRentPayment[]>(
    `/tenants/${tenantId}/rent-payments`,
  );
  return response.data;
}

export async function downloadTenantReceiptAsync(
  tenantId: string,
  rentPaymentId: string,
  period: string,
) {
  const response = await api.get<Blob>(
    `/tenants/${tenantId}/rent-payments/${rentPaymentId}/receipt`,
    { responseType: "blob" },
  );
  saveFile(response.data, `quittance-loyer-${period}.pdf`);
}
