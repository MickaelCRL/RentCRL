import { useNavigate } from "react-router-dom";
import { useSWRConfig } from "swr";
import PropertyForm from "../../components/properties/PropertyForm";
import PageHeader from "../../components/ui/PageHeader";
import { useNotification } from "../../contexts/NotificationContext";
import { useUserContext } from "../../contexts/UserContext";
import Property from "../../model/Property";
import { createPropertyAsync } from "../../services/properties/propertyServices";

function NewPropertyPage() {
  const { userContext } = useUserContext();
  const { notify } = useNotification();
  const { mutate } = useSWRConfig();
  const navigate = useNavigate();

  const handleSubmit = async (property: Property) => {
    const ownerId = userContext?.id;
    if (!ownerId) return;

    try {
      await createPropertyAsync(ownerId, property);
      await mutate(["properties", ownerId]);
      notify("Bien ajouté.");
      navigate("/properties");
    } catch {
      notify("Le bien n'a pas pu être ajouté.", "error");
    }
  };

  return (
    <>
      <PageHeader
        title="Ajouter un bien"
        breadcrumbs={[
          { label: "Biens", href: "/properties" },
          { label: "Ajouter un bien" },
        ]}
      />
      <PropertyForm
        submitLabel="Ajouter le bien"
        onSubmit={handleSubmit}
        onCancel={() => navigate("/properties")}
      />
    </>
  );
}

export default NewPropertyPage;
