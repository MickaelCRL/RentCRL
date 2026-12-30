import { useEffect, useState } from "react";
import { useAuth0 } from "@auth0/auth0-react";
import { useNavigate } from "react-router-dom";
import { Box, Button, CircularProgress, TextField } from "@mui/material";
import AuthLayout from "../components/layout/AuthLayout";
import { FormRow, FormSection } from "../components/ui/FormCard";
import { useNotification } from "../contexts/NotificationContext";
import { useUserContext } from "../contexts/UserContext";
import Regexes from "../model/Regexes";
import { createUserAsync } from "../services/users/userServices";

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
  const [isSubmitting, setIsSubmitting] = useState(false);

  useEffect(() => {
    if (isUserContextLoading) return;

    if (!isAuthenticated) {
      navigate("/");
    } else if (userContext?.id) {
      navigate(userContext.roles?.length ? "/dashboard" : "/welcome");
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

    setIsSubmitting(true);
    try {
      const newUser = await createUserAsync({
        firstName: firstName.trim(),
        lastName: lastName.trim(),
        phoneNumber,
      });
      setUserContext(newUser);
      navigate("/welcome");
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
    phoneNumberError === "";

  if (!user) return null;

  return (
    <AuthLayout
      title="Complétez votre profil"
      subtitle="Quelques informations pour créer votre compte."
    >
      <Box
        component="form"
        onSubmit={handleSubmit}
        sx={{ display: "flex", flexDirection: "column", gap: 3 }}
      >
        <FormSection title="Informations personnelles">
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
            "Continuer"
          )}
        </Button>
      </Box>
    </AuthLayout>
  );
};

export default Registration;
