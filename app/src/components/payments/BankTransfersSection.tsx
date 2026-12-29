import { Alert, Box, Button, Typography } from "@mui/material";
import { useState } from "react";
import { useUserContext } from "../../contexts/UserContext";
import BankTransfer from "../../model/BankTransfer";
import useBankTransfers from "../../services/bankTransfers/useBankTransfers";
import { formatCurrency, formatDate, formatPeriod } from "../../utils/format";
import DataTable, { DataTableColumn } from "../ui/DataTable";
import ErrorState from "../ui/ErrorState";
import StatusChip from "../ui/StatusChip";
import AllocateTransferDialog from "./AllocateTransferDialog";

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
        <>
          <StatusChip
            label={`Loyer ${transfer.periods.map(formatPeriod).join(", ")}`}
            tone="success"
          />
          {transfer.unallocatedAmount > 0 && (
            <Typography
              variant="caption"
              color="text.secondary"
              component="div"
            >
              {formatCurrency(transfer.unallocatedAmount)} versés en trop
            </Typography>
          )}
        </>
      );
    },
  },
];

function BankTransfersSection() {
  const { userContext } = useUserContext();
  const [selectedTransfer, setSelectedTransfer] = useState<BankTransfer>();
  const { transfers, isLoading, isError, mutate } = useBankTransfers(
    userContext?.id,
  );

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
            Un virement ne correspond au montant d'aucun loyer attendu. L'argent
            vous est bien reversé : indiquez seulement quel loyer il paie.
          </Alert>
        )}
        <DataTable
          columns={columns}
          rows={transfers ?? []}
          getRowId={(transfer) => transfer.id}
          isLoading={isLoading}
          renderActions={(transfer) =>
            transfer.periods.length === 0 && (
              <Button
                size="small"
                onClick={() => setSelectedTransfer(transfer)}
              >
                Attribuer
              </Button>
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
      {selectedTransfer && (
        <AllocateTransferDialog
          transfer={selectedTransfer}
          onClose={() => setSelectedTransfer(undefined)}
          onSaved={() => mutate()}
        />
      )}
    </Box>
  );
}

export default BankTransfersSection;
