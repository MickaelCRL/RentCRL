import { Skeleton } from "@mui/material";
import { useNavigate, useParams } from "react-router-dom";
import { useSWRConfig } from "swr";
import PropertyForm from "../../components/properties/PropertyForm";
import ErrorState from "../../components/ui/ErrorState";
import PageHeader from "../../components/ui/PageHeader";
import { useNotification } from "../../contexts/NotificationContext";
import { useUserContext } from "../../contexts/UserContext";
import Property from "../../model/Property";
import { updatePropertyAsync } from "../../services/properties/propertyServices";
import useProperty from "../../services/properties/useProperty";
import { layout } from "../../theme";

function EditPropertyPage() {
  const { id } = useParams();
  const { userContext } = useUserContext();
  const { notify } = useNotification();
  const { mutate } = useSWRConfig();
  const navigate = useNavigate();
  const { property, isLoading, isError } = useProperty(userContext?.id, id);

  const handleSubmit = async (updatedProperty: Property) => {
    const ownerId = userContext?.id;
    if (!ownerId) return;

    try {
      await updatePropertyAsync(ownerId, updatedProperty);
      await Promise.all([
        mutate(["properties", ownerId]),
        mutate(["property", ownerId, id]),
      ]);
      notify("Modifications enregistrées.");
      navigate("/properties");
    } catch {
      notify("Les modifications n'ont pas pu être enregistrées.", "error");
    }
  };

  const renderContent = () => {
    if (isLoading) {
      return (
        <Skeleton
          variant="rounded"
          height={420}
          sx={{ maxWidth: layout.formMaxWidth }}
        />
      );
    }

    if (isError || !property) {
      return <ErrorState message="Ce bien est introuvable." />;
    }

    return (
      <PropertyForm
        key={property.id}
        initialProperty={property}
        submitLabel="Enregistrer"
        onSubmit={handleSubmit}
        onCancel={() => navigate("/properties")}
      />
    );
  };

  return (
    <>
      <PageHeader
        title={property?.name ?? "Modifier le bien"}
        breadcrumbs={[
          { label: "Biens", href: "/properties" },
          { label: "Modifier" },
        ]}
      />
      {renderContent()}
    </>
  );
}

export default EditPropertyPage;
