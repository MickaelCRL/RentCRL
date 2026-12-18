import AddIcon from "@mui/icons-material/Add";
import DescriptionOutlinedIcon from "@mui/icons-material/DescriptionOutlined";
import { Button } from "@mui/material";
import { Link } from "react-router-dom";
import ContractsTable from "../components/contracts/ContractsTable";
import EmptyState from "../components/ui/EmptyState";
import ErrorState from "../components/ui/ErrorState";
import PageHeader from "../components/ui/PageHeader";
import { useUserContext } from "../contexts/UserContext";
import useContracts from "../services/contracts/useContracts";
import useProperties from "../services/properties/useProperties";
import useTenants from "../services/tenants/useTenants";

function Contracts() {
  const { userContext } = useUserContext();
  const {
    contracts,
    isLoading: isContractsLoading,
    isError,
    mutate,
  } = useContracts(userContext?.id);
  const { properties, isLoading: isPropertiesLoading } = useProperties(
    userContext?.id,
  );

  // Tenant names are a nice-to-have: the table falls back to emails if this fails
  const { tenants } = useTenants(userContext?.id);

  const isLoading = isContractsLoading || isPropertiesLoading;

  const createButton = (
    <Button
      variant="contained"
      startIcon={<AddIcon />}
      component={Link}
      to="/contracts/new"
    >
      Créer un bail
    </Button>
  );

  const renderContent = () => {
    if (isError) return <ErrorState onRetry={() => mutate()} />;

    if (!isLoading && (!contracts || contracts.length === 0)) {
      return (
        <EmptyState
          icon={<DescriptionOutlinedIcon />}
          title="Aucun bail pour le moment"
          description="Créez un bail pour l'un de vos biens, puis envoyez l'invitation à votre locataire depuis cette liste."
          action={createButton}
        />
      );
    }

    return (
      <ContractsTable
        contracts={contracts ?? []}
        properties={properties ?? []}
        tenants={tenants ?? []}
        isLoading={isLoading}
        onMutate={() => mutate()}
      />
    );
  };

  return (
    <>
      <PageHeader
        title="Baux"
        description="Vos contrats de location et l'état des invitations locataires."
        actions={contracts && contracts.length > 0 ? createButton : undefined}
      />
      {renderContent()}
    </>
  );
}

export default Contracts;
