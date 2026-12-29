import { Box, Typography } from "@mui/material";
import RentLine, { RentStatus } from "../../model/RentLine";
import { formatCurrency, formatDate } from "../../utils/format";
import { formatOccupancy, isProrated } from "../../utils/rents";
import DataTable, { DataTableColumn } from "../ui/DataTable";
import StatusChip, { StatusTone } from "../ui/StatusChip";
import ReceivedAmounts from "./ReceivedAmounts";
import RentActions from "./RentActions";

interface RentsTableProps {
  rents: RentLine[];
  isLoading?: boolean;
  onMutate: () => void;
}

const statusDisplay: Record<RentStatus, { label: string; tone: StatusTone }> = {
  Paid: { label: "Payé", tone: "success" },
  Late: { label: "En retard", tone: "error" },
  WaitingForHousingAid: { label: "Attente CAF", tone: "info" },
  Pending: { label: "À venir", tone: "neutral" },
};

function getReceiptLabel(rent: RentLine) {
  if (rent.receiptEmailedAt)
    return `Quittance envoyée par email le ${formatDate(rent.receiptEmailedAt)}`;
  // Downloaded by the tenant from their account
  if (rent.receiptDeliveredAt)
    return `Quittance remise le ${formatDate(rent.receiptDeliveredAt)}`;
  return rent.isElectronicReceiptAccepted
    ? "Quittance à envoyer"
    : "Quittance à remettre sur papier";
}

export default function RentsTable({
  rents,
  isLoading,
  onMutate,
}: RentsTableProps) {
  const columns: DataTableColumn<RentLine>[] = [
    {
      id: "property",
      header: "Bien",
      isPrimary: true,
      render: (rent) => rent.propertyName || "Bien supprimé",
    },
    {
      id: "tenant",
      header: "Locataire",
      render: (rent) =>
        `${rent.tenantFirstName} ${rent.tenantLastName}`.trim() || "—",
    },
    {
      id: "total",
      header: "Loyer CC",
      align: "right",
      width: 150,
      render: (rent) => (
        <Box>
          {formatCurrency(rent.total)}
          {isProrated(rent) && (
            <Typography
              variant="caption"
              color="text.secondary"
              component="div"
              sx={{ mt: 0.5 }}
            >
              {formatOccupancy(rent)}
            </Typography>
          )}
        </Box>
      ),
    },
    {
      id: "housingAid",
      header: "dont CAF",
      align: "right",
      width: 110,
      render: (rent) =>
        rent.familyAllowanceFundAmount > 0
          ? formatCurrency(rent.familyAllowanceFundAmount)
          : "—",
    },
    {
      id: "status",
      header: "Statut",
      width: 230,
      render: (rent) => {
        const { label, tone } = statusDisplay[rent.status];
        return (
          <Box>
            <StatusChip label={label} tone={tone} />
            {rent.paidAt && (
              <Typography
                variant="caption"
                color="text.secondary"
                component="div"
                sx={{ mt: 0.5 }}
              >
                le {formatDate(rent.paidAt)}
              </Typography>
            )}
            {rent.paidAt && (
              <Typography
                variant="caption"
                color="text.secondary"
                component="div"
                sx={{ whiteSpace: "normal" }}
              >
                {getReceiptLabel(rent)}
              </Typography>
            )}
            <ReceivedAmounts rent={rent} />
          </Box>
        );
      },
    },
  ];

  return (
    <DataTable
      columns={columns}
      rows={rents}
      getRowId={(rent) => rent.contractId}
      isLoading={isLoading}
      renderActions={(rent) => <RentActions rent={rent} onMutate={onMutate} />}
    />
  );
}
