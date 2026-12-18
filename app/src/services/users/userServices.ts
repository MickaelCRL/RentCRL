import api from "../../api";

// The API reads the email from the access token: a user can only load their own profile
export async function getCurrentUserAsync() {
  const response = await api.get(`/users`);
  return response.data;
}
