import { ReactNode, useEffect, useState } from "react";
import { useAuth0 } from "@auth0/auth0-react";
import { useNavigate } from "react-router-dom";
import HomeWorkOutlinedIcon from "@mui/icons-material/HomeWorkOutlined";
import KeyOutlinedIcon from "@mui/icons-material/KeyOutlined";
import { Alert, Box, Button, ButtonBase, Typography } from "@mui/material";
import AuthLayout from "../components/layout/AuthLayout";
import SpinnerLoading from "../components/ui/SpinnerLoading";
import { useUserContext } from "../contexts/UserContext";

type Role = "Owner" | "Tenant";

interface RoleOptionProps {
  icon: ReactNode;
  title: string;
  description: string;
  isSelected: boolean;
  onSelect: () => void;
}

function RoleOption({
  icon,
  title,
  description,
  isSelected,
  onSelect,
}: RoleOptionProps) {
  return (
    <ButtonBase
      onClick={onSelect}
      aria-pressed={isSelected}
      sx={{
        width: "100%",
        p: 2,
        gap: 2,
        justifyContent: "flex-start",
        textAlign: "left",
        borderRadius: 1,
        border: 1,
        borderColor: isSelected ? "primary.main" : "divider",
        bgcolor: isSelected ? "primary.light" : "background.paper",
        boxShadow: (theme) =>
          isSelected ? `inset 0 0 0 1px ${theme.palette.primary.main}` : "none",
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

function SelectRolePage() {
  const [role, setRole] = useState<Role | null>(null);
  const { isAuthenticated, isLoading } = useAuth0();
  const { userContext, setUserContext, isUserContextLoading } =
    useUserContext();
  const navigate = useNavigate();

  useEffect(() => {
    if (isLoading || isUserContextLoading) return;

    if (!isAuthenticated) {
      navigate("/");
    } else if (userContext?.id) {
      navigate("/dashboard");
    }
  }, [isAuthenticated, isLoading, isUserContextLoading, navigate, userContext]);

  const handleContinue = () => {
    if (role === "Owner") {
      setUserContext({ entityType: "Owner" });
      navigate("/registration");
    }
  };

  if (isLoading || isUserContextLoading || !isAuthenticated || userContext?.id) {
    return <SpinnerLoading />;
  }

  return (
    <AuthLayout
      title="Bienvenue sur RentCRL"
      subtitle="Comment allez-vous utiliser RentCRL ?"
    >
      <Box sx={{ display: "flex", flexDirection: "column", gap: 1.5 }}>
        <RoleOption
          icon={<HomeWorkOutlinedIcon />}
          title="Je suis propriétaire"
          description="Je gère mes biens, mes baux et mes quittances."
          isSelected={role === "Owner"}
          onSelect={() => setRole("Owner")}
        />
        <RoleOption
          icon={<KeyOutlinedIcon />}
          title="Je suis locataire"
          description="Je consulte mon bail et mes quittances."
          isSelected={role === "Tenant"}
          onSelect={() => setRole("Tenant")}
        />
      </Box>

      {role === "Tenant" ? (
        <Alert severity="info" sx={{ mt: 3 }}>
          L'accès locataire se fait sur invitation : ouvrez le lien reçu par
          email de la part de votre propriétaire.
        </Alert>
      ) : (
        <Button
          variant="contained"
          size="large"
          fullWidth
          disabled={!role}
          onClick={handleContinue}
          sx={{ mt: 3 }}
        >
          Continuer
        </Button>
      )}
    </AuthLayout>
  );
}

export default SelectRolePage;
