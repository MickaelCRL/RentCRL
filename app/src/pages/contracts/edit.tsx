import { Skeleton } from "@mui/material";
import { useNavigate, useParams } from "react-router-dom";
import ContractForm from "../../components/contracts/ContractForm";
import RentHistory from "../../components/contracts/RentHistory";
import ErrorState from "../../components/ui/ErrorState";
import PageHeader from "../../components/ui/PageHeader";
import { useNotification } from "../../contexts/NotificationContext";
import { useUserContext } from "../../contexts/UserContext";
import Contract from "../../model/Contract";
import { updateContractAsync } from "../../services/contracts/contractServices";
import useContracts from "../../services/contracts/useContracts";
import useProperties from "../../services/properties/useProperties";
import { layout } from "../../theme";
import { getContractErrorMessage } from "../../utils/contracts";

function EditContractPage() {
  const { id } = useParams();
  const { userContext } = useUserContext();
  const { notify } = useNotification();
  const navigate = useNavigate();
  const {
    contracts,
    isLoading: isContractsLoading,
    isError,
    mutate,
  } = useContracts(userContext?.id);
  const { properties, isLoading: isPropertiesLoading } = useProperties(
    userContext?.id,
  );
  const contract = contracts?.find((c) => c.id === id);

  const handleSubmit = async (updatedContract: Contract) => {
    if (!userContext?.id || !contract?.id) return;

    try {
      await updateContractAsync(userContext.id, contract.id, updatedContract);
      await mutate();
      notify("Bail mis à jour.");
      navigate("/contracts");
    } catch (error) {
      notify(
        getContractErrorMessage(error, "Le bail n'a pas pu être modifié."),
        "error",
      );
    }
  };

  const renderContent = () => {
    if (isContractsLoading || isPropertiesLoading) {
      return (
        <Skeleton
          variant="rounded"
          height={480}
          sx={{ maxWidth: layout.formMaxWidth }}
        />
      );
    }

    if (isError || !contract) {
      return <ErrorState message="Ce bail est introuvable." />;
    }

    return (
      <>
        <ContractForm
          key={contract.id}
          properties={properties ?? []}
          initialContract={contract}
          submitLabel="Enregistrer"
          onSubmit={handleSubmit}
          onCancel={() => navigate("/contracts")}
        />
        {contract.rents && contract.rents.length > 1 && (
          <RentHistory rents={contract.rents} />
        )}
      </>
    );
  };

  return (
    <>
      <PageHeader
        title="Modifier le bail"
        breadcrumbs={[
          { label: "Baux", href: "/contracts" },
          { label: "Modifier" },
        ]}
      />
      {renderContent()}
    </>
  );
}

export default EditContractPage;
