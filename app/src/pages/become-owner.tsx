import { useEffect, useState } from "react";
import { useAuth0 } from "@auth0/auth0-react";
import { useNavigate } from "react-router-dom";
import { Box, Button, CircularProgress } from "@mui/material";
import AuthLayout from "../components/layout/AuthLayout";
import CompanyFields from "../components/profile/CompanyFields";
import AddressFields from "../components/ui/AddressFields";
import { FormSection } from "../components/ui/FormCard";
import SpinnerLoading from "../components/ui/SpinnerLoading";
import { useNotification } from "../contexts/NotificationContext";
import { useUserContext } from "../contexts/UserContext";
import Address from "../model/Address";
import { createOwnerAsync } from "../services/users/ownerServices";
import { emptyAddress, isAddressComplete } from "../utils/address";
import {
  getCompanyValues,
  isCompanyComplete,
  toCompanyRequest,
} from "../utils/company";

// Adds the landlord details to an existing profile, for a new user or a tenant
function BecomeOwnerPage() {
  const { isAuthenticated, isLoading } = useAuth0();
  const { userContext, setUserContext, setActiveRole, isUserContextLoading } =
    useUserContext();
  const { notify } = useNotification();
  const navigate = useNavigate();

  const [address, setAddress] = useState<Address>(emptyAddress);
  const [company, setCompany] = useState(() => getCompanyValues());
  const [isSubmitting, setIsSubmitting] = useState(false);

  const isOwner = !!userContext?.roles?.includes("Owner");

  useEffect(() => {
    if (isLoading || isUserContextLoading) return;

    if (!isAuthenticated || !userContext?.id) {
      navigate("/");
    } else if (isOwner) {
      navigate("/dashboard");
    }
  }, [
    isAuthenticated,
    isLoading,
    isUserContextLoading,
    navigate,
    userContext?.id,
    isOwner,
  ]);

  if (!userContext?.id || isOwner) return <SpinnerLoading />;

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();

    setIsSubmitting(true);
    try {
      const owner = await createOwnerAsync({
        firstName: userContext.firstName,
        lastName: userContext.lastName,
        phoneNumber: userContext.phoneNumber,
        address,
        ...toCompanyRequest(company),
      });
      setActiveRole("Owner");
      setUserContext(owner);
      navigate("/dashboard");
    } catch {
      notify("Votre espace n'a pas pu être créé. Réessayez.", "error");
      setIsSubmitting(false);
    }
  };

  return (
    <AuthLayout
      title="Louer mon bien"
      subtitle="Ces informations figureront sur les quittances de vos locataires."
      maxWidth={640}
    >
      <Box
        component="form"
        onSubmit={handleSubmit}
        sx={{ display: "flex", flexDirection: "column", gap: 3 }}
      >
        <FormSection
          title="Bailleur"
          description={
            company.isCompany
              ? undefined
              : `Vous louez en votre nom : ${userContext.firstName} ${userContext.lastName}.`
          }
        >
          <CompanyFields values={company} onChange={setCompany} />
        </FormSection>

        <FormSection
          title="Adresse légale"
          description={
            company.isCompany
              ? "Celle du siège de la société, comme sur le Kbis."
              : undefined
          }
        >
          <AddressFields address={address} onChange={setAddress} />
        </FormSection>

        <Button
          type="submit"
          variant="contained"
          size="large"
          disabled={
            isSubmitting ||
            !isAddressComplete(address) ||
            !isCompanyComplete(company)
          }
          fullWidth
        >
          {isSubmitting ? (
            <CircularProgress size={22} color="inherit" />
          ) : (
            "Créer mon espace propriétaire"
          )}
        </Button>
      </Box>
    </AuthLayout>
  );
}

export default BecomeOwnerPage;
