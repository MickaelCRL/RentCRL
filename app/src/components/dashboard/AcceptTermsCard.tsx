import {
  Alert,
  Button,
  CircularProgress,
  Paper,
  Stack,
  Typography,
} from "@mui/material";
import { useState } from "react";
import { useUserContext } from "../../contexts/UserContext";
import TenantContract from "../../model/TenantContract";
import { acceptTermsAsync } from "../../services/contracts/contractServices";
import { layout } from "../../theme";
import TermsCheckbox from "../ui/TermsCheckbox";

interface AcceptTermsCardProps {
  contracts: TenantContract[];
  onAccepted: () => Promise<unknown>;
}

// For tenants who joined before the terms had to be accepted with the invitation
function AcceptTermsCard({ contracts, onAccepted }: AcceptTermsCardProps) {
  const { userContext } = useUserContext();
  const [isChecked, setIsChecked] = useState(false);
  const [isSaving, setIsSaving] = useState(false);
  const [hasError, setHasError] = useState(false);

  const handleAccept = async () => {
    const tenantId = userContext?.id;
    if (!tenantId) return;

    setIsSaving(true);
    setHasError(false);
    try {
      await Promise.all(
        contracts.map((c) => acceptTermsAsync(tenantId, c.contractId)),
      );
      await onAccepted();
    } catch {
      setHasError(true);
      setIsSaving(false);
    }
  };

  return (
    <Paper sx={{ p: { xs: 2, sm: 3 }, maxWidth: layout.formMaxWidth }}>
      <Stack spacing={2} sx={{ alignItems: "flex-start" }}>
        <Typography variant="h6">Avant de continuer</Typography>
        <Typography variant="body1">
          Acceptez les conditions d'utilisation pour accéder à votre bail et à
          vos quittances.
        </Typography>
        <TermsCheckbox isChecked={isChecked} onChange={setIsChecked} />
        {hasError && (
          <Alert severity="error">
            Votre accord n'a pas pu être enregistré. Réessayez.
          </Alert>
        )}
        <Button
          variant="contained"
          onClick={handleAccept}
          disabled={!isChecked || isSaving}
          startIcon={
            isSaving ? (
              <CircularProgress size={16} color="inherit" />
            ) : undefined
          }
        >
          Accepter et continuer
        </Button>
      </Stack>
    </Paper>
  );
}

export default AcceptTermsCard;
