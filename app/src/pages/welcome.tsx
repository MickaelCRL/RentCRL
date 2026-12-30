import { ReactNode, useEffect, useState } from "react";
import { useAuth0 } from "@auth0/auth0-react";
import { useNavigate } from "react-router-dom";
import HomeWorkOutlinedIcon from "@mui/icons-material/HomeWorkOutlined";
import KeyOutlinedIcon from "@mui/icons-material/KeyOutlined";
import MailOutlineIcon from "@mui/icons-material/MailOutline";
import { Alert, Box, ButtonBase, Typography } from "@mui/material";
import AuthLayout from "../components/layout/AuthLayout";
import SpinnerLoading from "../components/ui/SpinnerLoading";
import { useUserContext } from "../contexts/UserContext";
import usePendingInvitations from "../services/invitations/usePendingInvitations";

interface OptionProps {
  icon: ReactNode;
  title: string;
  description: string;
  onSelect: () => void;
}

function Option({ icon, title, description, onSelect }: OptionProps) {
  return (
    <ButtonBase
      onClick={onSelect}
      sx={{
        width: "100%",
        p: 2,
        gap: 2,
        justifyContent: "flex-start",
        textAlign: "left",
        borderRadius: 1,
        border: 1,
        borderColor: "divider",
        "&:hover": { borderColor: "primary.main" },
      }}
    >
      <Box sx={{ color: "primary.main", display: "flex" }}>{icon}</Box>
      <Box>
        <Typography variant="subtitle1">{title}</Typography>
        <Typography variant="body2" color="text.secondary">
          {description}
        </Typography>
      </Box>
    </ButtonBase>
  );
}

// First step after the profile: the role comes from what the user does, it is never asked
function WelcomePage() {
  const { isAuthenticated, isLoading } = useAuth0();
  const { userContext, activeRole, isUserContextLoading } = useUserContext();
  const { invitations, isLoading: isLoadingInvitations } =
    usePendingInvitations(userContext?.id);
  const [isJoining, setIsJoining] = useState(false);
  const navigate = useNavigate();

  useEffect(() => {
    if (isLoading || isUserContextLoading) return;

    if (!isAuthenticated || !userContext?.id) {
      navigate("/");
    } else if (activeRole) {
      navigate("/dashboard");
    }
  }, [
    isAuthenticated,
    isLoading,
    isUserContextLoading,
    navigate,
    userContext?.id,
    activeRole,
  ]);

  if (!userContext?.id || activeRole || isLoadingInvitations) {
    return <SpinnerLoading />;
  }

  return (
    <AuthLayout
      title={`Bienvenue ${userContext.firstName}`}
      subtitle={
        invitations.length > 0
          ? "Un propriétaire vous a invité à rejoindre votre logement."
          : "Que voulez-vous faire ?"
      }
    >
      <Box sx={{ display: "flex", flexDirection: "column", gap: 1.5 }}>
        {invitations.map((invitation) => (
          <Option
            key={invitation.contractId}
            icon={<MailOutlineIcon />}
            title={`Rejoindre ${invitation.propertyName}`}
            description={`Invitation de ${invitation.ownerFullName}`}
            onSelect={() =>
              navigate(`/invite?contractId=${invitation.contractId}`)
            }
          />
        ))}
        <Option
          icon={<HomeWorkOutlinedIcon />}
          title="Louer mon bien"
          description="Je gère mes biens, mes baux et mes quittances."
          onSelect={() => navigate("/become-owner")}
        />
        {invitations.length === 0 && (
          <Option
            icon={<KeyOutlinedIcon />}
            title="Rejoindre mon logement"
            description="Je consulte mon bail et mes quittances."
            onSelect={() => setIsJoining(true)}
          />
        )}
      </Box>

      {isJoining && (
        <Alert severity="info" sx={{ mt: 3 }}>
          Demandez à votre propriétaire de vous inviter avec l'adresse{" "}
          <strong>{userContext.email}</strong>, puis ouvrez le lien reçu par
          email.
        </Alert>
      )}
    </AuthLayout>
  );
}

export default WelcomePage;
