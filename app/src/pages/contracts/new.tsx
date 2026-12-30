import AddIcon from "@mui/icons-material/Add";
import HomeWorkOutlinedIcon from "@mui/icons-material/HomeWorkOutlined";
import { Button, Skeleton } from "@mui/material";
import { Link, useNavigate } from "react-router-dom";
import { useSWRConfig } from "swr";
import ContractForm from "../../components/contracts/ContractForm";
import EmptyState from "../../components/ui/EmptyState";
import PageHeader from "../../components/ui/PageHeader";
import { useNotification } from "../../contexts/NotificationContext";
import { useUserContext } from "../../contexts/UserContext";
import Contract from "../../model/Contract";
import { createContractAsync } from "../../services/contracts/contractServices";
import useProperties from "../../services/properties/useProperties";
import { layout } from "../../theme";
import { getContractErrorMessage } from "../../utils/contracts";

function NewContractPage() {
  const { userContext } = useUserContext();
  const { properties, isLoading } = useProperties(userContext?.id);
  const { notify } = useNotification();
  const { mutate } = useSWRConfig();
  const navigate = useNavigate();

  const handleSubmit = async (contract: Contract) => {
    const ownerId = userContext?.id;
    if (!ownerId) return;

    try {
      await createContractAsync(ownerId, contract);
      await mutate(["contracts", ownerId]);
      notify(
        "Bail créé. Vous pouvez maintenant envoyer l'invitation au locataire.",
      );
      navigate("/contracts");
    } catch (error) {
      notify(
        getContractErrorMessage(error, "Le bail n'a pas pu être créé."),
        "error",
      );
    }
  };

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

    return (
      <ContractForm
        properties={properties}
        submitLabel="Créer le bail"
        onSubmit={handleSubmit}
        onCancel={() => navigate("/contracts")}
      />
    );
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
