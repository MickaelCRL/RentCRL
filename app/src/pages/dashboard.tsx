import OwnerDashboard from "../components/dashboard/OwnerDashboard";
import TenantDashboard from "../components/dashboard/TenantDashboard";
import { useUserContext } from "../contexts/UserContext";

function Dashboard() {
  const { userContext } = useUserContext();

  return userContext?.entityType === "Owner" ? (
    <OwnerDashboard />
  ) : (
    <TenantDashboard />
  );
}

export default Dashboard;
