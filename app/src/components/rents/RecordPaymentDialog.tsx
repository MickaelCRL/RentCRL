import {
  Alert,
  Box,
  Button,
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  InputAdornment,
  Stack,
  TextField,
  Typography,
} from "@mui/material";
import { AxiosError } from "axios";
import { useState } from "react";
import { useNotification } from "../../contexts/NotificationContext";
import { useUserContext } from "../../contexts/UserContext";
import RentLine from "../../model/RentLine";
import { recordRentPaymentAsync } from "../../services/rents/rentServices";
import {
  formatCurrency,
  formatDate,
  formatPeriod,
  toDateInputValue,
} from "../../utils/format";

interface RecordPaymentDialogProps {
  rent: RentLine;
  open: boolean;
  onClose: () => void;
  onRecorded: () => void;
}

const conflictMessages: Record<string, string> = {
  RentAlreadyPaid: "Ce loyer est déjà enregistré comme payé.",
  ContractHasNoTenant: "Le locataire n'a pas encore accepté l'invitation.",
  ContractNotActiveForPeriod: "Le bail n'est pas en cours sur ce mois.",
};

// A receipt (quittance) can only be issued for a rent paid in full: the owner
// confirms the payment date and the housing aid actually received this month.
function RecordPaymentDialog({
  rent,
  open,
  onClose,
  onRecorded,
}: RecordPaymentDialogProps) {
  const { userContext } = useUserContext();
  const { notify } = useNotification();
  const today = toDateInputValue();

  const [paidAt, setPaidAt] = useState(today);
  const [housingAid, setHousingAid] = useState(
    String(rent.familyAllowanceFundAmount),
  );
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState<string>();

  const housingAidValue = Number(housingAid || 0);
  const isHousingAidValid =
    housingAidValue >= 0 && housingAidValue <= rent.total;
  const isValid = !!paidAt && paidAt <= today && isHousingAidValid;
  const [year, month] = rent.period.split("-").map(Number);
  const lastDayOfMonth = new Date(year, month, 0).getDate();
  const isProrated =
    Number(rent.occupancyStart.slice(8, 10)) !== 1 ||
    Number(rent.occupancyEnd.slice(8, 10)) !== lastDayOfMonth;

  const handleSubmit = async () => {
    if (!userContext?.id || !isValid) return;

    setIsSaving(true);
    setError(undefined);
    try {
      await recordRentPaymentAsync(userContext.id, rent.contractId, {
        period: rent.period,
        // Noon local time keeps the same calendar day once converted to UTC
        paidAt: new Date(`${paidAt}T12:00:00`).toISOString(),
        familyAllowanceFundAmount: housingAidValue,
      });
      notify(`Loyer de ${formatPeriod(rent.period)} enregistré comme payé.`);
      onRecorded();
      onClose();
    } catch (e) {
      const response = (e as AxiosError<{ code?: string }>).response;
      const code = response?.data?.code;
      setError(
        (code && conflictMessages[code]) ??
          "Le paiement n'a pas pu être enregistré. Vérifiez les montants et la date.",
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
      <DialogTitle>Marquer le loyer comme payé</DialogTitle>
      <DialogContent>
        <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
          {rent.propertyName} · {rent.tenantFirstName} {rent.tenantLastName} ·{" "}
          {formatPeriod(rent.period)}
        </Typography>

        <Stack spacing={1} sx={{ mb: 3 }}>
          <Row label="Loyer hors charges" value={formatCurrency(rent.rent)} />
          <Row
            label="Provision pour charges"
            value={formatCurrency(rent.charges)}
          />
          <Row label="Total" value={formatCurrency(rent.total)} isBold />
          {isProrated && (
            <Typography variant="caption" color="text.secondary">
              Montants calculés au prorata de l'occupation du{" "}
              {formatDate(rent.occupancyStart)} au{" "}
              {formatDate(rent.occupancyEnd)}.
            </Typography>
          )}
        </Stack>

        <Stack spacing={2}>
          <TextField
            label="Date de paiement"
            type="date"
            value={paidAt}
            onChange={(e) => setPaidAt(e.target.value)}
            slotProps={{
              inputLabel: { shrink: true },
              htmlInput: { max: today },
            }}
            required
          />
          <TextField
            label="Aide au logement reçue (CAF)"
            type="number"
            value={housingAid}
            onChange={(e) => setHousingAid(e.target.value)}
            error={!isHousingAidValid}
            helperText={
              isHousingAidValid
                ? `Reste versé par le locataire : ${formatCurrency(rent.total - housingAidValue)}`
                : "L'aide doit être comprise entre 0 et le total du loyer."
            }
            slotProps={{
              input: {
                endAdornment: <InputAdornment position="end">€</InputAdornment>,
              },
              htmlInput: { min: 0, step: "0.01" },
            }}
          />
        </Stack>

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

function Row({
  label,
  value,
  isBold = false,
}: {
  label: string;
  value: string;
  isBold?: boolean;
}) {
  return (
    <Box sx={{ display: "flex", justifyContent: "space-between" }}>
      <Typography variant="body2" sx={{ fontWeight: isBold ? 600 : 400 }}>
        {label}
      </Typography>
      <Typography
        variant="body2"
        sx={{
          fontWeight: isBold ? 600 : 400,
          fontVariantNumeric: "tabular-nums",
        }}
      >
        {value}
      </Typography>
    </Box>
  );
}

export default RecordPaymentDialog;
