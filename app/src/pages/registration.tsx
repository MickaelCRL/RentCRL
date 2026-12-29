import { useEffect, useState } from "react";
import { useAuth0 } from "@auth0/auth0-react";
import { useNavigate } from "react-router-dom";
import { Box, Button, CircularProgress, TextField } from "@mui/material";
import AuthLayout from "../components/layout/AuthLayout";
import CompanyFields from "../components/profile/CompanyFields";
import AddressFields from "../components/ui/AddressFields";
import { FormRow, FormSection } from "../components/ui/FormCard";
import { useNotification } from "../contexts/NotificationContext";
import { useUserContext } from "../contexts/UserContext";
import Address from "../model/Address";
import Owner from "../model/Owner";
import Regexes from "../model/Regexes";
import { createOwnerAsync } from "../services/users/ownerServices";
import { emptyAddress, isAddressComplete } from "../utils/address";
import {
  getCompanyValues,
  isCompanyComplete,
  toCompanyRequest,
} from "../utils/company";

const Registration = () => {
  const { user, isAuthenticated } = useAuth0();
  const { userContext, setUserContext, isUserContextLoading } =
    useUserContext();
  const { notify } = useNotification();
  const navigate = useNavigate();

  const [firstName, setFirstName] = useState(user?.given_name || "");
  const [lastName, setLastName] = useState(user?.family_name || "");
  const [phoneNumber, setPhoneNumber] = useState("");
  const [phoneNumberError, setPhoneNumberError] = useState("");
  const [address, setAddress] = useState<Address>(emptyAddress);
  const [company, setCompany] = useState(() => getCompanyValues());
  const [isSubmitting, setIsSubmitting] = useState(false);

  useEffect(() => {
    if (isUserContextLoading) return;

    if (!isAuthenticated) {
      navigate("/");
    } else if (userContext?.id) {
      navigate("/dashboard");
    } else if (!userContext?.entityType) {
      navigate("/select-role");
    }
  }, [isAuthenticated, isUserContextLoading, navigate, userContext]);

  useEffect(() => {
    if (user?.given_name && !firstName) setFirstName(user.given_name);
    if (user?.family_name && !lastName) setLastName(user.family_name);
  }, [user]);

  const handlePhoneChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const value = e.target.value;
    setPhoneNumber(value);
    setPhoneNumberError(
      value.match(Regexes.phoneNumber) ? "" : "Numéro de téléphone invalide",
    );
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();

    const owner: Owner = {
      auth0Id: user?.sub,
      lastName: lastName.trim(),
      firstName: firstName.trim(),
      email: user?.email,
      phoneNumber,
      entityType: "Owner",
      address,
      ...toCompanyRequest(company),
    };

    setIsSubmitting(true);
    try {
      const response = await createOwnerAsync(owner);
      setUserContext(response);
      navigate("/dashboard");
    } catch {
      notify("Votre profil n'a pas pu être créé. Réessayez.", "error");
    } finally {
      setIsSubmitting(false);
    }
  };

  const isFormValid =
    firstName.trim() !== "" &&
    lastName.trim() !== "" &&
    phoneNumber !== "" &&
    phoneNumberError === "" &&
    isAddressComplete(address) &&
    isCompanyComplete(company);

  if (!user) return null;

  return (
    <AuthLayout
      title="Complétez votre profil"
      subtitle="Ces informations figureront sur les quittances de vos locataires."
      maxWidth={640}
    >
      <Box
        component="form"
        onSubmit={handleSubmit}
        sx={{ display: "flex", flexDirection: "column", gap: 3 }}
      >
        <FormSection title="Informations personnelles">
          <CompanyFields values={company} onChange={setCompany} />
          <FormRow>
            <TextField
              label="Prénom"
              value={firstName}
              onChange={(e) => setFirstName(e.target.value)}
              required
            />
            <TextField
              label="Nom"
              value={lastName}
              onChange={(e) => setLastName(e.target.value)}
              required
            />
          </FormRow>
          <TextField label="Adresse mail" value={user.email || ""} disabled />
          <TextField
            label="Téléphone"
            value={phoneNumber}
            onChange={handlePhoneChange}
            error={!!phoneNumberError}
            helperText={phoneNumberError || "Format : +33612345678"}
            required
          />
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
          disabled={isSubmitting || !isFormValid}
          fullWidth
        >
          {isSubmitting ? (
            <CircularProgress size={22} color="inherit" />
          ) : (
            "Terminer l'inscription"
          )}
        </Button>
      </Box>
    </AuthLayout>
  );
};

export default Registration;
