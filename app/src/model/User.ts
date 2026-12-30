// The same person can be both: rent out a place and be the tenant of another one
export type Role = "Owner" | "Tenant";

interface User {
  id?: string;
  lastName?: string;
  firstName?: string;
  email?: string;
  phoneNumber?: string;
  roles?: Role[];
}

export default User;
