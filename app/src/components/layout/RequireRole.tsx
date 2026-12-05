import { Navigate, Outlet } from "react-router-dom";
import { useUserContext } from "../../contexts/UserContext";
import User from "../../model/User";

interface RequireRoleProps {
  role: NonNullable<User["entityType"]>;
}

// Keeps a tenant out of owner-only pages (the API would answer 401 anyway).
function RequireRole({ role }: RequireRoleProps) {
  const { userContext } = useUserContext();

  if (userContext?.entityType !== role) {
    return <Navigate to="/dashboard" replace />;
  }

  return <Outlet />;
}

export default RequireRole;
