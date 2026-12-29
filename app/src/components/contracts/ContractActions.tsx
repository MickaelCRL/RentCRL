import DeleteOutlineIcon from "@mui/icons-material/DeleteOutline";
import EditOutlinedIcon from "@mui/icons-material/EditOutlined";
import EventBusyOutlinedIcon from "@mui/icons-material/EventBusyOutlined";
import ForwardToInboxOutlinedIcon from "@mui/icons-material/ForwardToInboxOutlined";
import { Box, CircularProgress, IconButton, Tooltip } from "@mui/material";
import { AxiosError } from "axios";
import { useState } from "react";
import { Link } from "react-router-dom";
import { useNotification } from "../../contexts/NotificationContext";
import { useUserContext } from "../../contexts/UserContext";
import Contract from "../../model/Contract";
import {
  deleteContractByIdAsync,
  inviteTenantAsync,
} from "../../services/contracts/contractServices";
import { getContractErrorMessage, hasEnded } from "../../utils/contracts";
import ConfirmDialog from "../ui/ConfirmDialog";
import EndContractDialog from "./EndContractDialog";

interface ContractActionsProps {
  contract: Contract;
  onMutate: () => void;
}

export default function ContractActions({
  contract,
  onMutate,
}: ContractActionsProps) {
  const [isSending, setIsSending] = useState(false);
  const [isEndDialogOpen, setIsEndDialogOpen] = useState(false);
  const [isDeleteDialogOpen, setIsDeleteDialogOpen] = useState(false);
  const { userContext } = useUserContext();
  const { notify } = useNotification();

  const isEnded = hasEnded(contract);
  const canInvite = !contract.tenantId && !isEnded;
  const canEnd = !!contract.tenantId && !isEnded;
  const endActionLabel = contract.endDate
    ? "Changer la date de fin du bail"
    : "Mettre fin au bail";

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
        notify(
          "L'invitation n'a pas pu être envoyée. Réessayez plus tard.",
          "error",
        );
      }
    } finally {
      setIsSending(false);
    }
  };

  const handleDelete = async () => {
    if (!userContext?.id || !contract.id) return;

    try {
      await deleteContractByIdAsync(userContext.id, contract.id);
      notify("Bail supprimé.");
      onMutate();
    } catch (error) {
      notify(
        getContractErrorMessage(error, "Le bail n'a pas pu être supprimé."),
        "error",
      );
    }
  };

  return (
    <Box sx={{ display: "flex", justifyContent: "flex-end", gap: 0.5 }}>
      {canInvite && (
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
      <Tooltip title="Modifier">
        <IconButton
          size="small"
          component={Link}
          to={`/contracts/${contract.id}/edit`}
          aria-label="Modifier"
        >
          <EditOutlinedIcon fontSize="small" />
        </IconButton>
      </Tooltip>
      {canEnd && (
        <Tooltip title={endActionLabel}>
          <IconButton
            size="small"
            onClick={() => setIsEndDialogOpen(true)}
            aria-label={endActionLabel}
          >
            <EventBusyOutlinedIcon fontSize="small" />
          </IconButton>
        </Tooltip>
      )}
      <Tooltip title="Supprimer">
        <IconButton
          size="small"
          onClick={() => setIsDeleteDialogOpen(true)}
          aria-label="Supprimer"
        >
          <DeleteOutlineIcon fontSize="small" />
        </IconButton>
      </Tooltip>

      {/* Mounted on demand so the form starts from the current lease */}
      {isEndDialogOpen && (
        <EndContractDialog
          contract={contract}
          open
          onClose={() => setIsEndDialogOpen(false)}
          onEnded={onMutate}
        />
      )}
      <ConfirmDialog
        open={isDeleteDialogOpen}
        title="Supprimer ce bail ?"
        message={
          contract.tenantId
            ? "Le locataire perdra l'accès à ce bail. Cette action est irréversible. Pour un départ, utilisez plutôt « Mettre fin au bail »."
            : "Le lien d'invitation ne fonctionnera plus. Cette action est irréversible."
        }
        confirmLabel="Supprimer"
        isDestructive
        onClose={() => setIsDeleteDialogOpen(false)}
        onConfirm={handleDelete}
      />
    </Box>
  );
}
