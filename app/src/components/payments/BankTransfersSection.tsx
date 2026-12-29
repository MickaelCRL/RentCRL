import CheckIcon from "@mui/icons-material/Check";
import { Alert, Box, IconButton, Tooltip, Typography } from "@mui/material";
import { useNotification } from "../../contexts/NotificationContext";
import { useUserContext } from "../../contexts/UserContext";
import BankTransfer from "../../model/BankTransfer";
import { reviewBankTransferAsync } from "../../services/bankTransfers/bankTransferServices";
import useBankTransfers from "../../services/bankTransfers/useBankTransfers";
import { formatCurrency, formatDate, formatPeriod } from "../../utils/format";
import DataTable, { DataTableColumn } from "../ui/DataTable";
import ErrorState from "../ui/ErrorState";
import StatusChip from "../ui/StatusChip";

const columns: DataTableColumn<BankTransfer>[] = [
  {
    id: "origin",
    header: "Origine",
    isPrimary: true,
    render: (transfer) =>
      transfer.source === "FamilyAllowanceFund"
        ? "CAF"
        : transfer.propertyName || "Bail supprimé",
  },
  {
    id: "date",
    header: "Reçu le",
    width: 130,
    render: (transfer) => formatDate(transfer.receivedAt),
  },
  {
    id: "sender",
    header: "Émetteur et libellé",
    render: (transfer) => (
      <Box>
        {transfer.senderName || "—"}
        {transfer.reference && (
          <Typography variant="caption" color="text.secondary" component="div">
            {transfer.reference}
          </Typography>
        )}
      </Box>
    ),
  },
  {
    id: "amount",
    header: "Montant",
    align: "right",
    width: 120,
    render: (transfer) => formatCurrency(transfer.amount),
  },
  {
    id: "status",
    header: "Attribution",
    width: 190,
    render: (transfer) => {
      if (transfer.needsReview)
        return <StatusChip label="À vérifier" tone="warning" />;
      if (transfer.periods.length === 0) return <StatusChip label="Vérifié" />;
      return (
        <StatusChip
          label={`Loyer ${transfer.periods.map(formatPeriod).join(", ")}`}
          tone="success"
        />
      );
    },
  },
];

function BankTransfersSection() {
  const { userContext } = useUserContext();
  const { notify } = useNotification();
  const { transfers, isLoading, isError, mutate } = useBankTransfers(
    userContext?.id,
  );

  const handleReview = async (transfer: BankTransfer) => {
    if (!userContext?.id) return;
    try {
      await reviewBankTransferAsync(userContext.id, transfer.id);
      await mutate();
    } catch {
      notify("Le virement n'a pas pu être mis à jour.", "error");
    }
  };

  const renderContent = () => {
    if (isError) return <ErrorState onRetry={() => mutate()} />;

    if (!isLoading && (!transfers || transfers.length === 0)) {
      return (
        <Typography variant="body2" color="text.secondary">
          Les virements reçus apparaîtront ici.
        </Typography>
      );
    }

    return (
      <>
        {transfers?.some((t) => t.needsReview) && (
          <Alert severity="warning" sx={{ mb: 2 }}>
            Un virement ne correspond à aucun loyer attendu. L'argent vous est
            bien reversé : si le loyer est réglé, marquez-le comme payé dans la
            page Loyers, puis validez le virement ici.
          </Alert>
        )}
        <DataTable
          columns={columns}
          rows={transfers ?? []}
          getRowId={(transfer) => transfer.id}
          isLoading={isLoading}
          renderActions={(transfer) =>
            transfer.needsReview && (
              <Tooltip title="Marquer comme vérifié">
                <IconButton
                  size="small"
                  onClick={() => handleReview(transfer)}
                  aria-label="Marquer comme vérifié"
                >
                  <CheckIcon fontSize="small" />
                </IconButton>
              </Tooltip>
            )
          }
        />
      </>
    );
  };

  return (
    <Box>
      <Typography variant="h6" sx={{ mb: 2 }}>
        Virements reçus
      </Typography>
      {renderContent()}
    </Box>
  );
}

export default BankTransfersSection;
