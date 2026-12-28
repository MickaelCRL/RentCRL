import AddIcon from "@mui/icons-material/Add";
import DescriptionOutlinedIcon from "@mui/icons-material/DescriptionOutlined";
import EuroOutlinedIcon from "@mui/icons-material/EuroOutlined";
import ForwardToInboxOutlinedIcon from "@mui/icons-material/ForwardToInboxOutlined";
import HomeWorkOutlinedIcon from "@mui/icons-material/HomeWorkOutlined";
import { Alert, Box, Button } from "@mui/material";
import { Link } from "react-router-dom";
import { useUserContext } from "../../contexts/UserContext";
import useContracts from "../../services/contracts/useContracts";
import useProperties from "../../services/properties/useProperties";
import { formatCurrency } from "../../utils/format";
import PageHeader from "../ui/PageHeader";
import StatCard from "./StatCard";

function OwnerDashboard() {
  const { userContext } = useUserContext();
  const { properties, isLoading: isPropertiesLoading } = useProperties(
    userContext?.id,
  );
  const { contracts, isLoading: isContractsLoading } = useContracts(
    userContext?.id,
  );

  const activeContracts = (contracts ?? []).filter((c) => c.tenantId);
  const pendingContracts = (contracts ?? []).filter((c) => !c.tenantId);
  const monthlyRent = activeContracts.reduce(
    (sum, c) => sum + (c.rent ?? 0) + (c.charges ?? 0),
    0,
  );
  const isLoading = isPropertiesLoading || isContractsLoading;

  return (
    <>
      <PageHeader
        title={`Bonjour ${userContext?.firstName ?? ""}`}
        description="Vue d'ensemble de votre activité locative."
        actions={
          <Button
            variant="contained"
            startIcon={<AddIcon />}
            component={Link}
            to="/contracts/new"
          >
            Créer un bail
          </Button>
        }
      />

      <Box
        sx={{
          display: "grid",
          gridTemplateColumns: {
            xs: "1fr",
            sm: "repeat(2, 1fr)",
            lg: "repeat(4, 1fr)",
          },
          gap: 2,
          mb: 3,
        }}
      >
        <StatCard
          label="Biens"
          value={properties?.length ?? 0}
          icon={<HomeWorkOutlinedIcon />}
          isLoading={isLoading}
        />
        <StatCard
          label="Baux actifs"
          value={activeContracts.length}
          icon={<DescriptionOutlinedIcon />}
          isLoading={isLoading}
        />
        <StatCard
          label="Invitations en attente"
          value={pendingContracts.length}
          icon={<ForwardToInboxOutlinedIcon />}
          isLoading={isLoading}
        />
        <StatCard
          label="Loyers charges comprises (baux actifs)"
          value={formatCurrency(monthlyRent)}
          icon={<EuroOutlinedIcon />}
          isLoading={isLoading}
        />
      </Box>

      {!isLoading && pendingContracts.length > 0 && (
        <Alert
          severity="info"
          action={
            <Button
              color="inherit"
              size="small"
              component={Link}
              to="/contracts"
            >
              Voir les baux
            </Button>
          }
        >
          {pendingContracts.length === 1
            ? "Un locataire n'a pas encore accepté son invitation."
            : `${pendingContracts.length} locataires n'ont pas encore accepté leur invitation.`}
        </Alert>
      )}
    </>
  );
}

export default OwnerDashboard;
