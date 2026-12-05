import AddIcon from "@mui/icons-material/Add";
import HomeWorkOutlinedIcon from "@mui/icons-material/HomeWorkOutlined";
import { Button } from "@mui/material";
import { Link } from "react-router-dom";
import PropertiesTable from "../components/properties/PropertiesTable";
import EmptyState from "../components/ui/EmptyState";
import ErrorState from "../components/ui/ErrorState";
import PageHeader from "../components/ui/PageHeader";
import { useUserContext } from "../contexts/UserContext";
import useProperties from "../services/properties/useProperties";

function Properties() {
  const { userContext } = useUserContext();
  const { properties, isLoading, isError, mutate } = useProperties(
    userContext?.id,
  );

  const addButton = (
    <Button
      variant="contained"
      startIcon={<AddIcon />}
      component={Link}
      to="/properties/new"
    >
      Ajouter un bien
    </Button>
  );

  const renderContent = () => {
    if (isError) return <ErrorState onRetry={() => mutate()} />;

    if (!isLoading && (!properties || properties.length === 0)) {
      return (
        <EmptyState
          icon={<HomeWorkOutlinedIcon />}
          title="Aucun bien pour le moment"
          description="Ajoutez votre premier logement pour pouvoir ensuite créer un bail et inviter votre locataire."
          action={addButton}
        />
      );
    }

    return (
      <PropertiesTable
        properties={properties ?? []}
        isLoading={isLoading}
        onMutate={() => mutate()}
      />
    );
  };

  return (
    <>
      <PageHeader
        title="Biens"
        description="Les logements que vous mettez en location."
        actions={properties && properties.length > 0 ? addButton : undefined}
      />
      {renderContent()}
    </>
  );
}

export default Properties;
