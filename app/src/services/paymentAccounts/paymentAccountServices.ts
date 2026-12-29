import api from "../../api";
import PaymentAccount from "../../model/PaymentAccount";

export async function getPaymentAccountAsync(
  ownerId: string,
): Promise<PaymentAccount> {
  const response = await api.get<PaymentAccount>(
    `/owners/${ownerId}/payment-account`,
  );
  return response.data;
}

// Returns the single-use link to the Stripe form
export async function startOnboardingAsync(ownerId: string): Promise<string> {
  const response = await api.post<{ url: string }>(
    `/owners/${ownerId}/payment-account/onboarding`,
  );
  return response.data.url;
}
