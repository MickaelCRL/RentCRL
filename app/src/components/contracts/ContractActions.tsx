import ForwardToInboxOutlinedIcon from "@mui/icons-material/ForwardToInboxOutlined";
import {
  Alert,
  Box,
  CircularProgress,
  IconButton,
  Snackbar,
  Tooltip,
} from "@mui/material";
import { AxiosError } from "axios";
import { useState } from "react";
import { useUserContext } from "../../contexts/UserContext";
import { inviteTenantAsync } from "../../services/contracts/contractServices";

interface ContractActionsProps {
  contractId: string;
  isPending: boolean;
  onMutate: () => void;
}

interface Notification {
  severity: "success" | "error";
  message: string;
}

export default function ContractActions({
  contractId,
  isPending,
  onMutate,
}: ContractActionsProps) {
  const [isSending, setIsSending] = useState(false);
  const [notification, setNotification] = useState<Notification | null>(null);
  const { userContext } = useUserContext();

  const handleInvite = async () => {
    const ownerId = userContext?.id;
    if (!ownerId) return;

    setIsSending(true);
    try {
      await inviteTenantAsync(ownerId, contractId);
      setNotification({
        severity: "success",
        message: "Invitation envoyée au locataire.",
      });
    } catch (error) {
      const status = (error as AxiosError).response?.status;
      if (status === 409) {
        setNotification({
          severity: "error",
          message: "Ce bail est déjà rattaché à un locataire.",
        });
        onMutate();
      } else {
        setNotification({
          severity: "error",
          message: "L'invitation n'a pas pu être envoyée. Réessayez plus tard.",
        });
      }
    } finally {
      setIsSending(false);
    }
  };

  return (
    <Box sx={{ display: "flex", justifyContent: "flex-end", gap: 0.5 }}>
      {isPending && (
        <Tooltip title="Envoyer l'invitation au locataire">
          <span>
            <IconButton
              size="small"
              onClick={handleInvite}
              disabled={isSending}
              aria-label="Envoyer l'invitation"
            >
              {isSending ? (
                <CircularProgress size={18} />
              ) : (
                <ForwardToInboxOutlinedIcon fontSize="small" />
              )}
            </IconButton>
          </span>
        </Tooltip>
      )}

      <Snackbar
        open={!!notification}
        anchorOrigin={{ vertical: "top", horizontal: "center" }}
        autoHideDuration={4000}
        onClose={() => setNotification(null)}
      >
        <Alert
          severity={notification?.severity}
          sx={{ width: "100%" }}
          onClose={() => setNotification(null)}
        >
          {notification?.message}
        </Alert>
      </Snackbar>
    </Box>
  );
}
