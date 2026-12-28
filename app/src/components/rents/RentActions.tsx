import CheckCircleOutlineIcon from "@mui/icons-material/CheckCircleOutline";
import FileDownloadOutlinedIcon from "@mui/icons-material/FileDownloadOutlined";
import ForwardToInboxOutlinedIcon from "@mui/icons-material/ForwardToInboxOutlined";
import UndoOutlinedIcon from "@mui/icons-material/UndoOutlined";
import { Box, CircularProgress, IconButton, Tooltip } from "@mui/material";
import { ReactElement, useState } from "react";
import { useNotification } from "../../contexts/NotificationContext";
import { useUserContext } from "../../contexts/UserContext";
import RentLine from "../../model/RentLine";
import {
  deleteRentPaymentAsync,
  downloadOwnerReceiptAsync,
  sendReceiptAsync,
} from "../../services/rents/rentServices";
import { formatPeriod } from "../../utils/format";
import ConfirmDialog from "../ui/ConfirmDialog";
import RecordPaymentDialog from "./RecordPaymentDialog";

interface RentActionsProps {
  rent: RentLine;
  onMutate: () => void;
}

type PendingAction = "download" | "send";

export default function RentActions({ rent, onMutate }: RentActionsProps) {
  const { userContext } = useUserContext();
  const { notify } = useNotification();
  const [isRecordOpen, setIsRecordOpen] = useState(false);
  const [isCancelOpen, setIsCancelOpen] = useState(false);
  const [pendingAction, setPendingAction] = useState<PendingAction>();

  const ownerId = userContext?.id;
  const rentPaymentId = rent.rentPaymentId;
  const tenantName = `${rent.tenantFirstName} ${rent.tenantLastName}`.trim();

  const run = async (
    action: PendingAction,
    task: () => Promise<void>,
    errorMessage: string,
  ) => {
    setPendingAction(action);
    try {
      await task();
    } catch {
      notify(errorMessage, "error");
    } finally {
      setPendingAction(undefined);
    }
  };

  const handleDownload = () =>
    ownerId &&
    rentPaymentId &&
    run(
      "download",
      () => downloadOwnerReceiptAsync(ownerId, rentPaymentId, rent.period),
      "La quittance n'a pas pu être téléchargée.",
    );

  const handleSend = () =>
    ownerId &&
    rentPaymentId &&
    run(
      "send",
      async () => {
        await sendReceiptAsync(ownerId, rentPaymentId);
        notify(`Quittance envoyée à ${tenantName || "votre locataire"}.`);
      },
      "La quittance n'a pas pu être envoyée. Réessayez plus tard.",
    );

  const handleCancel = async () => {
    if (!ownerId || !rentPaymentId) return;
    try {
      await deleteRentPaymentAsync(ownerId, rentPaymentId);
      notify("Paiement annulé.");
      onMutate();
    } catch {
      notify("Le paiement n'a pas pu être annulé.", "error");
    }
  };

  if (!rentPaymentId) {
    return (
      <Box sx={{ display: "flex", justifyContent: "flex-end" }}>
        <ActionButton
          title="Marquer comme payé"
          icon={<CheckCircleOutlineIcon fontSize="small" />}
          onClick={() => setIsRecordOpen(true)}
        />
        {isRecordOpen && (
          <RecordPaymentDialog
            rent={rent}
            open={isRecordOpen}
            onClose={() => setIsRecordOpen(false)}
            onRecorded={onMutate}
          />
        )}
      </Box>
    );
  }

  return (
    <Box sx={{ display: "flex", justifyContent: "flex-end", gap: 0.5 }}>
      <ActionButton
        title="Télécharger la quittance"
        icon={<FileDownloadOutlinedIcon fontSize="small" />}
        onClick={handleDownload}
        isLoading={pendingAction === "download"}
        disabled={!!pendingAction}
      />
      <ActionButton
        title="Envoyer la quittance par email"
        icon={<ForwardToInboxOutlinedIcon fontSize="small" />}
        onClick={handleSend}
        isLoading={pendingAction === "send"}
        disabled={!!pendingAction}
      />
      <ActionButton
        title="Annuler le paiement"
        icon={<UndoOutlinedIcon fontSize="small" />}
        onClick={() => setIsCancelOpen(true)}
        disabled={!!pendingAction}
      />

      <ConfirmDialog
        open={isCancelOpen}
        title="Annuler ce paiement ?"
        message={`Le loyer de ${formatPeriod(rent.period)} repassera en attente. Une quittance déjà envoyée au locataire reste valable de son côté.`}
        confirmLabel="Annuler le paiement"
        isDestructive
        onClose={() => setIsCancelOpen(false)}
        onConfirm={handleCancel}
      />
    </Box>
  );
}

interface ActionButtonProps {
  title: string;
  icon: ReactElement;
  onClick: () => void;
  isLoading?: boolean;
  disabled?: boolean;
}

function ActionButton({
  title,
  icon,
  onClick,
  isLoading = false,
  disabled = false,
}: ActionButtonProps) {
  return (
    <Tooltip title={title}>
      <span>
        <IconButton
          size="small"
          onClick={onClick}
          disabled={disabled}
          aria-label={title}
        >
          {isLoading ? <CircularProgress size={18} /> : icon}
        </IconButton>
      </span>
    </Tooltip>
  );
}
