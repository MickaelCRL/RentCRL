import {
  Alert,
  Button,
  Checkbox,
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  FormControlLabel,
  Skeleton,
  Stack,
  Typography,
} from "@mui/material";
import { AxiosError } from "axios";
import { useState } from "react";
import { useNotification } from "../../contexts/NotificationContext";
import { useUserContext } from "../../contexts/UserContext";
import BankTransfer from "../../model/BankTransfer";
import RentLine from "../../model/RentLine";
import {
  allocateBankTransferAsync,
  reviewBankTransferAsync,
} from "../../services/bankTransfers/bankTransferServices";
import useUnpaidRents from "../../services/rents/useUnpaidRents";
import { formatCurrency, formatDate, formatPeriod } from "../../utils/format";
import { getRemainingAmount } from "../../utils/rents";

interface AllocateTransferDialogProps {
  transfer: BankTransfer;
  onClose: () => void;
  onSaved: () => void;
}

const conflictMessages: Record<string, string> = {
  RentAlreadyPaid: "Ce loyer est déjà payé.",
  BankTransferAlreadyAllocated: "Ce virement est déjà attribué à un loyer.",
  SelectedRentNotPayable: "Ce virement ne peut pas payer ce loyer.",
};

const getKey = (rent: RentLine) => `${rent.contractId}/${rent.period}`;

// The amount matched no expected rent: the owner says which months it pays
function AllocateTransferDialog({
  transfer,
  onClose,
  onSaved,
}: AllocateTransferDialogProps) {
  const { userContext } = useUserContext();
  const { notify } = useNotification();
  const { unpaidRents, isLoading, isError, mutate } = useUnpaidRents(
    userContext?.id,
  );
  const [selectedKeys, setSelectedKeys] = useState<string[]>([]);
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState<string>();

  // The IBAN of a tenant only pays the rents of their own lease
  const rents = (unpaidRents ?? []).filter(
    (r) =>
      transfer.source === "FamilyAllowanceFund" ||
      r.contractId === transfer.contractId,
  );
  const selectedRents = rents.filter((r) => selectedKeys.includes(getKey(r)));
  const difference =
    transfer.amount -
    selectedRents.reduce((sum, r) => sum + getRemainingAmount(r), 0);

  const toggle = (key: string) =>
    setSelectedKeys((keys) =>
      keys.includes(key) ? keys.filter((k) => k !== key) : [...keys, key],
    );

  const save = async (
    action: (ownerId: string) => Promise<void>,
    message: string,
  ) => {
    if (!userContext?.id) return;

    setIsSaving(true);
    setError(undefined);
    try {
      await action(userContext.id);
      notify(message);
      mutate();
      onSaved();
      onClose();
    } catch (e) {
      const code = (e as AxiosError<{ code?: string }>).response?.data?.code;
      setError(
        (code && conflictMessages[code]) ||
          "Le virement n'a pas pu être mis à jour.",
      );
    } finally {
      setIsSaving(false);
    }
  };

  const handleAllocate = () =>
    save(
      (ownerId) =>
        allocateBankTransferAsync(
          ownerId,
          transfer.id,
          selectedRents.map(({ contractId, period }) => ({
            contractId,
            period,
          })),
        ),
      "Virement attribué au loyer.",
    );

  const handleReview = () =>
    save(
      (ownerId) => reviewBankTransferAsync(ownerId, transfer.id),
      "Virement vérifié, aucun loyer n'a été modifié.",
    );

  const renderRents = () => {
    if (isLoading) return <Skeleton variant="rounded" height={80} />;
    if (isError)
      return (
        <Alert severity="error">
          Les loyers à payer n'ont pas pu être chargés.
        </Alert>
      );
    if (rents.length === 0)
      return (
        <Typography variant="body2" color="text.secondary">
          Aucun loyer à payer pour ce virement.
        </Typography>
      );

    return (
      <Stack>
        {rents.map((rent) => (
          <FormControlLabel
            key={getKey(rent)}
            control={
              <Checkbox
                checked={selectedKeys.includes(getKey(rent))}
                onChange={() => toggle(getKey(rent))}
              />
            }
            label={
              <>
                {formatPeriod(rent.period)} · {rent.tenantFirstName}{" "}
                {rent.tenantLastName}
                <Typography
                  variant="caption"
                  color="text.secondary"
                  component="div"
                >
                  {rent.propertyName} · reste{" "}
                  {formatCurrency(getRemainingAmount(rent))}
                </Typography>
              </>
            }
          />
        ))}
      </Stack>
    );
  };

  return (
    <Dialog
      open
      onClose={isSaving ? undefined : onClose}
      fullWidth
      maxWidth="sm"
    >
      <DialogTitle>Attribuer le virement</DialogTitle>
      <DialogContent>
        <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
          {formatCurrency(transfer.amount)} reçus le{" "}
          {formatDate(transfer.receivedAt)}
          {transfer.senderName && ` de ${transfer.senderName}`}. Quels loyers
          paie-t-il ?
        </Typography>

        {renderRents()}

        {selectedRents.length > 0 && (
          <Alert severity="info" sx={{ mt: 2 }}>
            {difference > 0 &&
              `Le loyer sera complet. ${formatCurrency(difference)} ont été versés en trop : à rembourser ou à déduire avec le locataire.`}
            {difference === 0 &&
              "Le loyer sera complet : il passera en « Payé » et la quittance partira au locataire."}
            {difference < 0 &&
              `Le virement sera compté en acompte : il restera ${formatCurrency(-difference)} à recevoir avant la quittance.`}
          </Alert>
        )}
        {error && (
          <Alert severity="error" sx={{ mt: 2 }}>
            {error}
          </Alert>
        )}
      </DialogContent>
      <DialogActions>
        {transfer.needsReview && (
          <Button
            onClick={handleReview}
            disabled={isSaving}
            sx={{ mr: "auto" }}
          >
            Aucun loyer à payer
          </Button>
        )}
        <Button onClick={onClose} disabled={isSaving}>
          Annuler
        </Button>
        <Button
          variant="contained"
          onClick={handleAllocate}
          disabled={selectedRents.length === 0 || isSaving}
          startIcon={
            isSaving ? (
              <CircularProgress size={16} color="inherit" />
            ) : undefined
          }
        >
          Attribuer
        </Button>
      </DialogActions>
    </Dialog>
  );
}

export default AllocateTransferDialog;
