import { useEffect, useState } from "react";
import { useAuth0 } from "@auth0/auth0-react";
import { useNavigate, useSearchParams } from "react-router-dom";
import {
  Alert,
  Box,
  Button,
  CircularProgress,
  Container,
  Divider,
  Paper,
  TextField,
  Typography,
} from "@mui/material";
import { AxiosError } from "axios";
import Header from "../components/Header";
import SpinnerLoading from "../components/ui/SpinnerLoading";
import { useUserContext } from "../contexts/UserContext";
import Regexes from "../model/Regexes";
import useInvitation from "../services/invitations/useInvitation";
import { acceptInvitationAsync } from "../services/invitations/invitationServices";
import {
  clearPendingInvitation,
  savePendingInvitation,
} from "../services/invitations/pendingInvitation";

const conflictMessages: Record<string, string> = {
  TenantAlreadyAssigned: "Ce bail est déjà rattaché à un autre compte locataire.",
  EmailAlreadyUsedByOwner:
    "Cette adresse email est déjà utilisée par un compte propriétaire. Demandez à votre propriétaire de vous inviter avec une autre adresse.",
};

const currencyFormatter = new Intl.NumberFormat("fr-FR", {
  style: "currency",
  currency: "EUR",
});

function InvitePage() {
  const [searchParams] = useSearchParams();
  const contractId = searchParams.get("contractId") ?? undefined;
  const {
    user,
    isAuthenticated,
    isLoading: isAuth0Loading,
    loginWithRedirect,
    logout,
  } = useAuth0();
  const { setUserContext } = useUserContext();
  const navigate = useNavigate();

  const { invitation, isLoading, errorStatus, isError } = useInvitation(
    isAuthenticated ? contractId : undefined,
  );

  const [firstName, setFirstName] = useState("");
  const [lastName, setLastName] = useState("");
  const [phoneNumber, setPhoneNumber] = useState("");
  const [phoneNumberError, setPhoneNumberError] = useState("");
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [submitError, setSubmitError] = useState("");

  useEffect(() => {
    if (user?.given_name && !firstName) setFirstName(user.given_name);
    if (user?.family_name && !lastName) setLastName(user.family_name);
  }, [user]);

  useEffect(() => {
    // Any final outcome ends the pending invitation, so the home page stops redirecting here
    if (invitation?.isAccepted || isError) {
      clearPendingInvitation();
    }
  }, [invitation, isError]);

  const handleLogin = (isSignup: boolean) => {
    if (contractId) savePendingInvitation(contractId);

    loginWithRedirect({
      appState: { returnTo: `/invite?contractId=${contractId}` },
      authorizationParams: isSignup ? { screen_hint: "signup" } : undefined,
    });
  };

  const handleLogout = () => {
    logout({ logoutParams: { returnTo: window.location.origin } });
  };

  const handlePhoneChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const value = e.target.value;
    setPhoneNumber(value);
    setPhoneNumberError(
      value.match(Regexes.phoneNumber) ? "" : "Numéro de téléphone invalide",
    );
  };

  const handleAccept = async () => {
    if (!contractId || !invitation) return;

    setIsSubmitting(true);
    setSubmitError("");

    try {
      const tenant = await acceptInvitationAsync(
        contractId,
        invitation.requiresProfile
          ? {
              firstName: firstName.trim(),
              lastName: lastName.trim(),
              phoneNumber,
            }
          : {},
      );
      clearPendingInvitation();
      setUserContext(tenant);
      navigate("/dashboard");
    } catch (error) {
      const response = (error as AxiosError<{ code?: string }>).response;
      const conflictMessage =
        response?.status === 409 && response.data?.code
          ? conflictMessages[response.data.code]
          : undefined;
      setSubmitError(
        conflictMessage ??
          "Impossible d'accepter l'invitation pour le moment. Réessayez plus tard.",
      );
    } finally {
      setIsSubmitting(false);
    }
  };

  const isProfileValid =
    firstName.trim() !== "" &&
    lastName.trim() !== "" &&
    phoneNumber !== "" &&
    phoneNumberError === "";

  const renderContent = () => {
    if (!contractId) {
      return <Alert severity="error">Lien d'invitation invalide.</Alert>;
    }

    if (!isAuthenticated) {
      return (
        <>
          <Typography variant="body1" color="text.secondary" sx={{ mb: 3 }}>
            Votre propriétaire vous invite à rejoindre RentCRL pour consulter
            votre bail et récupérer vos quittances. Créez votre compte avec
            l'adresse email sur laquelle vous avez reçu l'invitation.
          </Typography>
          <Box sx={{ display: "flex", flexDirection: "column", gap: 1.5 }}>
            <Button
              variant="contained"
              size="large"
              onClick={() => handleLogin(true)}
            >
              Créer mon compte
            </Button>
            <Button variant="text" onClick={() => handleLogin(false)}>
              J'ai déjà un compte
            </Button>
          </Box>
        </>
      );
    }

    if (isLoading) {
      return (
        <Box sx={{ display: "flex", justifyContent: "center", py: 4 }}>
          <CircularProgress />
        </Box>
      );
    }

    if (isError || !invitation) {
      if (errorStatus === 403) {
        return (
          <>
            <Alert severity="warning" sx={{ mb: 2 }}>
              Cette invitation est destinée à une autre adresse email. Vous
              êtes connecté avec <strong>{user?.email}</strong>.
            </Alert>
            <Button variant="outlined" onClick={handleLogout} fullWidth>
              Se déconnecter
            </Button>
          </>
        );
      }

      return (
        <Alert severity="error">
          {errorStatus === 404
            ? "Cette invitation n'existe pas ou a été supprimée."
            : "Impossible de charger l'invitation."}
        </Alert>
      );
    }

    if (invitation.isAccepted) {
      return (
        <>
          <Alert severity="success" sx={{ mb: 2 }}>
            Vous avez déjà accepté cette invitation.
          </Alert>
          <Button
            variant="contained"
            onClick={() => navigate("/dashboard")}
            fullWidth
          >
            Accéder à mon espace
          </Button>
        </>
      );
    }

    return (
      <>
        <Box sx={{ mb: 3 }}>
          <Typography variant="body1">
            <strong>
              {invitation.ownerFirstName} {invitation.ownerLastName}
            </strong>{" "}
            vous invite à rejoindre le bail du logement{" "}
            <strong>{invitation.propertyName}</strong>.
          </Typography>
          <Box sx={{ display: "flex", gap: 4, mt: 2 }}>
            <Box>
              <Typography variant="caption" color="text.secondary">
                Loyer
              </Typography>
              <Typography variant="subtitle1">
                {currencyFormatter.format(invitation.rent)}
              </Typography>
            </Box>
            <Box>
              <Typography variant="caption" color="text.secondary">
                Début du bail
              </Typography>
              <Typography variant="subtitle1">
                {new Date(invitation.startDate).toLocaleDateString("fr-FR")}
              </Typography>
            </Box>
          </Box>
        </Box>

        {invitation.requiresProfile && (
          <>
            <Divider sx={{ mb: 3 }} />
            <Typography
              variant="subtitle1"
              color="text.secondary"
              sx={{ mb: 2 }}
            >
              Complétez votre profil
            </Typography>
            <Box sx={{ display: "flex", flexDirection: "column", gap: 2 }}>
              <TextField
                label="Nom"
                value={lastName}
                onChange={(e) => setLastName(e.target.value)}
                required
                fullWidth
              />
              <TextField
                label="Prénom"
                value={firstName}
                onChange={(e) => setFirstName(e.target.value)}
                required
                fullWidth
              />
              <TextField
                label="Adresse mail"
                value={user?.email || ""}
                disabled
                fullWidth
              />
              <TextField
                label="Téléphone"
                value={phoneNumber}
                onChange={handlePhoneChange}
                error={!!phoneNumberError}
                helperText={phoneNumberError}
                required
                fullWidth
              />
            </Box>
          </>
        )}

        {submitError && (
          <Alert severity="error" sx={{ mt: 2 }}>
            {submitError}
          </Alert>
        )}

        <Button
          variant="contained"
          size="large"
          onClick={handleAccept}
          disabled={
            isSubmitting || (invitation.requiresProfile && !isProfileValid)
          }
          fullWidth
          sx={{ mt: 3 }}
        >
          {isSubmitting ? (
            <CircularProgress size={24} color="inherit" />
          ) : (
            "Accepter l'invitation"
          )}
        </Button>
      </>
    );
  };

  if (isAuth0Loading) return <SpinnerLoading />;

  return (
    <>
      <Header />
      <Container maxWidth="sm" sx={{ mt: 15, mb: 5 }}>
        <Paper elevation={3} sx={{ p: 4, borderRadius: 3 }}>
          <Typography variant="h5" gutterBottom>
            Invitation à rejoindre RentCRL
          </Typography>
          {renderContent()}
        </Paper>
      </Container>
    </>
  );
}

export default InvitePage;
