import AddIcon from "@mui/icons-material/Add";
import HomeWorkOutlinedIcon from "@mui/icons-material/HomeWorkOutlined";
import { Button, Skeleton } from "@mui/material";
import { Link } from "react-router-dom";
import NewContractForm from "../../components/contracts/NewContractForm";
import EmptyState from "../../components/ui/EmptyState";
import PageHeader from "../../components/ui/PageHeader";
import { useUserContext } from "../../contexts/UserContext";
import useProperties from "../../services/properties/useProperties";
import { layout } from "../../theme";

function NewContractPage() {
  const { userContext } = useUserContext();
  const { properties, isLoading } = useProperties(userContext?.id);

  const renderContent = () => {
    if (isLoading) {
      return (
        <Skeleton
          variant="rounded"
          height={480}
          sx={{ maxWidth: layout.formMaxWidth }}
        />
      );
    }

    if (!properties || properties.length === 0) {
      return (
        <EmptyState
          icon={<HomeWorkOutlinedIcon />}
          title="Ajoutez d'abord un bien"
          description="Un bail est toujours rattaché à l'un de vos logements."
          action={
            <Button
              variant="contained"
              startIcon={<AddIcon />}
              component={Link}
              to="/properties/new"
            >
              Ajouter un bien
            </Button>
          }
        />
      );
    }

    return <NewContractForm properties={properties} />;
  };

  return (
    <>
      <PageHeader
        title="Créer un bail"
        breadcrumbs={[
          { label: "Baux", href: "/contracts" },
          { label: "Créer un bail" },
        ]}
      />
      {renderContent()}
    </>
  );
}

export default NewContractPage;
