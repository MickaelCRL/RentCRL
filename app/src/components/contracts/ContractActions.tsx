import ForwardToInboxOutlinedIcon from "@mui/icons-material/ForwardToInboxOutlined";
import { Box, CircularProgress, IconButton, Tooltip } from "@mui/material";
import { AxiosError } from "axios";
import { useState } from "react";
import { useNotification } from "../../contexts/NotificationContext";
import { useUserContext } from "../../contexts/UserContext";
import Contract from "../../model/Contract";
import { inviteTenantAsync } from "../../services/contracts/contractServices";

interface ContractActionsProps {
  contract: Contract;
  onMutate: () => void;
}

export default function ContractActions({
  contract,
  onMutate,
}: ContractActionsProps) {
  const [isSending, setIsSending] = useState(false);
  const { userContext } = useUserContext();
  const { notify } = useNotification();

  const isPending = !contract.tenantId;

  const handleInvite = async () => {
    if (!userContext?.id || !contract.id) return;

    setIsSending(true);
    try {
      await inviteTenantAsync(userContext.id, contract.id);
      notify(`Invitation envoyée à ${contract.tenantEmail}.`);
    } catch (error) {
      if ((error as AxiosError).response?.status === 409) {
        notify("Ce bail est déjà rattaché à un locataire.", "warning");
        onMutate();
      } else {
        notify("L'invitation n'a pas pu être envoyée. Réessayez plus tard.", "error");
      }
    } finally {
      setIsSending(false);
    }
  };

  if (!isPending) return null;

  return (
    <Box sx={{ display: "flex", justifyContent: "flex-end" }}>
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
    </Box>
  );
}
