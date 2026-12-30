import { useAuth0 } from "@auth0/auth0-react";
import { Alert, Box, Button, Container, Typography } from "@mui/material";
import { useEffect } from "react";
import { useNavigate } from "react-router-dom";
import SpinnerLoading from "./components/ui/SpinnerLoading";
import { useUserContext } from "./contexts/UserContext";
import useUser from "./services/users/useUser";
import { getPendingInvitation } from "./services/invitations/pendingInvitation";
import logo from "./static/img/logo.svg";

function App() {
  const {
    isAuthenticated,
    isLoading,
    user,
    error: auth0Error,
    loginWithRedirect,
  } = useAuth0();
  const { setUserContext } = useUserContext();
  const email = user?.email || "";
  const {
    user: userSwr,
    isLoading: isLoadingSwr,
    isNotFound,
  } = useUser(email);
  const navigate = useNavigate();

  useEffect(() => {
    if (isLoading || !isAuthenticated || !email || isLoadingSwr) return;

    const pendingContractId = getPendingInvitation();
    if (pendingContractId) {
      navigate(`/invite?contractId=${pendingContractId}`);
    } else if (userSwr) {
      setUserContext(userSwr);
      navigate(userSwr.roles?.length ? "/dashboard" : "/welcome");
    } else if (isNotFound) {
      navigate("/registration");
    }
  }, [isAuthenticated, isLoading, isLoadingSwr, userSwr, isNotFound, email, navigate, setUserContext]);

  if (isLoading || (isAuthenticated && (!email || isLoadingSwr))) {
    return <SpinnerLoading />;
  }

  return (
    <Box
      sx={{
        minHeight: "100vh",
        display: "flex",
        alignItems: "center",
        bgcolor: "background.default",
      }}
    >
      <Container maxWidth="sm" sx={{ textAlign: "center", py: 6 }}>
        <Box
          component="img"
          src={logo}
          alt="RentCRL"
          sx={{ width: "100%", maxWidth: 360, mb: 2 }}
        />
        <Typography variant="h4" component="h1" gutterBottom>
          La gestion locative, simplement
        </Typography>
        <Typography variant="body1" color="text.secondary" sx={{ mb: 4 }}>
          Gérez vos biens et vos baux, invitez vos locataires et automatisez vos
          quittances.
        </Typography>

        {auth0Error && (
          <Alert severity="warning" sx={{ mb: 3, textAlign: "left" }}>
            {auth0Error.message}
            {getPendingInvitation() &&
              " Une fois votre email vérifié, reconnectez-vous : vous serez redirigé vers votre invitation."}
          </Alert>
        )}

        <Button
          variant="contained"
          size="large"
          onClick={() => loginWithRedirect()}
          sx={{ px: 5 }}
        >
          Se connecter
        </Button>
      </Container>
    </Box>
  );
}

export default App;
