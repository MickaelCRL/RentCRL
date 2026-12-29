import CheckCircleOutlineIcon from "@mui/icons-material/CheckCircleOutline";
import FileDownloadOutlinedIcon from "@mui/icons-material/FileDownloadOutlined";
import ForwardToInboxOutlinedIcon from "@mui/icons-material/ForwardToInboxOutlined";
import UndoOutlinedIcon from "@mui/icons-material/UndoOutlined";
import { Box, CircularProgress, IconButton, Tooltip } from "@mui/material";
import { AxiosError } from "axios";
import { ReactElement, useState } from "react";
import { useNotification } from "../../contexts/NotificationContext";
import { useUserContext } from "../../contexts/UserContext";
import RentLine from "../../model/RentLine";
import {
  deleteRentPaymentAsync,
  downloadOwnerReceiptAsync,
  sendReceiptAsync,
} from "../../services/rents/rentServices";
import { formatDate, formatPeriod } from "../../utils/format";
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
  const [isResendOpen, setIsResendOpen] = useState(false);
  const [pendingAction, setPendingAction] = useState<PendingAction>();

  const ownerId = userContext?.id;
  const rentPaymentId = rent.rentPaymentId;
  const tenantName = `${rent.tenantFirstName} ${rent.tenantLastName}`.trim();

  const getSendLabel = () => {
    if (!rent.isElectronicReceiptAccepted)
      return "Le locataire n'a pas encore accepté les conditions d'utilisation : téléchargez la quittance et remettez-la sur papier";
    return rent.receiptEmailedAt
      ? "Renvoyer la quittance par email"
      : "Envoyer la quittance par email";
  };
  const sendLabel = getSendLabel();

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
        onMutate();
      },
      "La quittance n'a pas pu être envoyée. Réessayez plus tard.",
    );

  const handleCancel = async () => {
    if (!ownerId || !rentPaymentId) return;
    try {
      await deleteRentPaymentAsync(ownerId, rentPaymentId);
      notify("Paiement annulé.");
    } catch (error) {
      const isFinal = (error as AxiosError).response?.status === 409;
      notify(
        isFinal
          ? "Ce paiement est définitif : le locataire a déjà sa quittance, ou l'argent est arrivé par virement."
          : "Le paiement n'a pas pu être annulé.",
        "error",
      );
    }
    onMutate();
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
        title={sendLabel}
        icon={<ForwardToInboxOutlinedIcon fontSize="small" />}
        onClick={() =>
          rent.receiptEmailedAt ? setIsResendOpen(true) : handleSend()
        }
        isLoading={pendingAction === "send"}
        disabled={!!pendingAction || !rent.isElectronicReceiptAccepted}
      />
      {rent.canBeCancelled && (
        <ActionButton
          title="Annuler le paiement"
          icon={<UndoOutlinedIcon fontSize="small" />}
          onClick={() => setIsCancelOpen(true)}
          disabled={!!pendingAction}
        />
      )}

      <ConfirmDialog
        open={isResendOpen}
        title="Renvoyer la quittance ?"
        message={`${tenantName || "Votre locataire"} a déjà reçu la quittance de ${formatPeriod(rent.period)} par email le ${formatDate(rent.receiptEmailedAt ?? "")}.`}
        confirmLabel="Renvoyer"
        onClose={() => setIsResendOpen(false)}
        onConfirm={async () => {
          await handleSend();
        }}
      />
      <ConfirmDialog
        open={isCancelOpen}
        title="Annuler ce paiement ?"
        message={`Le loyer de ${formatPeriod(rent.period)} repassera en attente. À utiliser pour corriger une erreur de saisie : une fois la quittance remise au locataire, le paiement est définitif.`}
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
