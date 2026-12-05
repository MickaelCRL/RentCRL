import HomeOutlinedIcon from "@mui/icons-material/HomeOutlined";
import { useUserContext } from "../../contexts/UserContext";
import EmptyState from "../ui/EmptyState";
import PageHeader from "../ui/PageHeader";

// Placeholder until the tenant space (Phase 3): lease details and receipts.
function TenantDashboard() {
  const { userContext } = useUserContext();

  return (
    <>
      <PageHeader title={`Bonjour ${userContext?.firstName ?? ""}`} />
      <EmptyState
        icon={<HomeOutlinedIcon />}
        title="Votre espace locataire arrive bientôt"
        description="Vous pourrez y consulter votre bail et télécharger vos quittances de loyer."
      />
    </>
  );
}

export default TenantDashboard;
