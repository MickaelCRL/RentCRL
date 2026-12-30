import OwnerDashboard from "../components/dashboard/OwnerDashboard";
import TenantDashboard from "../components/dashboard/TenantDashboard";
import { useUserContext } from "../contexts/UserContext";

function Dashboard() {
  const { activeRole } = useUserContext();

  return activeRole === "Owner" ? (
    <OwnerDashboard />
  ) : (
    <TenantDashboard />
  );
}

export default Dashboard;
