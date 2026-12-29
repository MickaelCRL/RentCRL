import {
  Alert,
  Button,
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  TextField,
  Typography,
} from "@mui/material";
import { useState } from "react";
import { useNotification } from "../../contexts/NotificationContext";
import { useUserContext } from "../../contexts/UserContext";
import Contract from "../../model/Contract";
import { updateContractAsync } from "../../services/contracts/contractServices";
import {
  getContractErrorMessage,
  getDay,
  hasEnded,
} from "../../utils/contracts";
import { formatDate, toDateInputValue } from "../../utils/format";

interface EndContractDialogProps {
  contract: Contract;
  open: boolean;
  onClose: () => void;
  onEnded: () => void;
}

// Ending a lease sets its last day: the last rent is then prorated by the API
function EndContractDialog({
  contract,
  open,
  onClose,
  onEnded,
}: EndContractDialogProps) {
  const { userContext } = useUserContext();
  const { notify } = useNotification();
  const [endDate, setEndDate] = useState(
    getDay(contract.endDate) || toDateInputValue(),
  );
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState<string>();

  const isValid = endDate > getDay(contract.startDate);

  const handleSubmit = async () => {
    if (!userContext?.id || !contract.id || !isValid) return;

    setIsSaving(true);
    setError(undefined);
    try {
      await updateContractAsync(userContext.id, contract.id, {
        ...contract,
        endDate,
      });
      notify(
        hasEnded({ endDate })
          ? `Le bail est terminé depuis le ${formatDate(endDate)}.`
          : `Le bail reste actif jusqu'au ${formatDate(endDate)} inclus, puis passera en « Terminé ».`,
      );
      onEnded();
      onClose();
    } catch (e) {
      setError(
        getContractErrorMessage(
          e,
          "La fin du bail n'a pas pu être enregistrée.",
        ),
      );
    } finally {
      setIsSaving(false);
    }
  };

  return (
    <Dialog
      open={open}
      onClose={isSaving ? undefined : onClose}
      fullWidth
      maxWidth="xs"
    >
      <DialogTitle>Mettre fin au bail</DialogTitle>
      <DialogContent>
        <Typography variant="body2" color="text.secondary" sx={{ mb: 3 }}>
          Le dernier loyer sera calculé au prorata des jours occupés. Le
          locataire garde l'accès à ses quittances. Si un mois déjà quittancé va
          au-delà de cette date, remboursez-lui les jours payés en trop.
        </Typography>
        <TextField
          label="Dernier jour du bail"
          type="date"
          value={endDate}
          onChange={(e) => setEndDate(e.target.value)}
          error={!isValid}
          helperText={
            isValid ? undefined : "La fin du bail doit être après le début."
          }
          slotProps={{ inputLabel: { shrink: true } }}
          fullWidth
          required
        />
        {error && (
          <Alert severity="error" sx={{ mt: 2 }}>
            {error}
          </Alert>
        )}
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose} disabled={isSaving}>
          Annuler
        </Button>
        <Button
          variant="contained"
          onClick={handleSubmit}
          disabled={!isValid || isSaving}
          startIcon={
            isSaving ? (
              <CircularProgress size={16} color="inherit" />
            ) : undefined
          }
        >
          Enregistrer
        </Button>
      </DialogActions>
    </Dialog>
  );
}

export default EndContractDialog;
