import api from "../../api";
import User from "../../model/User";

// The API reads the email from the access token: a user can only load their own profile
export async function getCurrentUserAsync() {
  const response = await api.get(`/users`);
  return response.data;
}

// Common profile, without any role yet
export async function createUserAsync(
  profile: Pick<User, "firstName" | "lastName" | "phoneNumber">,
): Promise<User> {
  const response = await api.post<User>("/users", profile);
  return response.data;
}
