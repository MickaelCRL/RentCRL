import { Navigate, Outlet } from "react-router-dom";
import { useUserContext } from "../../contexts/UserContext";
import { Role } from "../../model/User";

interface RequireRoleProps {
  role: Role;
}

// Keeps the tenant space out of owner-only pages (the API would answer 401 anyway).
function RequireRole({ role }: RequireRoleProps) {
  const { activeRole } = useUserContext();

  if (activeRole !== role) {
    return <Navigate to="/dashboard" replace />;
  }

  return <Outlet />;
}

export default RequireRole;
