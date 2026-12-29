import { Box, Typography } from "@mui/material";
import Contract from "../../model/Contract";
import Property from "../../model/Property";
import Tenant from "../../model/Tenant";
import { hasEnded, isCurrent } from "../../utils/contracts";
import {
  formatCurrency,
  formatPeriod,
  formatShortDate,
  getPeriod,
} from "../../utils/format";
import DataTable, { DataTableColumn } from "../ui/DataTable";
import StatusChip from "../ui/StatusChip";
import ContractActions from "./ContractActions";

interface ContractsTableProps {
  contracts: Contract[];
  properties: Property[];
  tenants: Tenant[];
  isLoading?: boolean;
  onMutate: () => void;
}

export default function ContractsTable({
  contracts,
  properties,
  tenants,
  isLoading,
  onMutate,
}: ContractsTableProps) {
  const getPropertyName = (propertyId?: string) =>
    properties.find((p) => p.id === propertyId)?.name ?? "Bien supprimé";

  const columns: DataTableColumn<Contract>[] = [
    {
      id: "property",
      header: "Bien",
      isPrimary: true,
      render: (contract) => getPropertyName(contract.propertyId),
    },
    {
      id: "tenant",
      header: "Locataire",
      // Name once the invitation is accepted, email until then
      render: (contract) => {
        const tenant = tenants.find((t) => t.id === contract.tenantId);
        if (!tenant) return contract.tenantEmail || "—";

        return (
          <Box sx={{ minWidth: 0 }}>
            <Typography variant="body2" noWrap>
              {tenant.firstName} {tenant.lastName}
            </Typography>
            <Typography
              variant="caption"
              color="text.secondary"
              noWrap
              component="div"
            >
              {tenant.email}
            </Typography>
          </Box>
        );
      },
    },
    {
      id: "rent",
      header: "Loyer CC",
      align: "right",
      width: 120,
      render: (contract) => (
        <>
          {formatCurrency((contract.rent ?? 0) + (contract.charges ?? 0))}
          {(contract.amountsApplyFrom ?? "") > getPeriod() && (
            <Typography
              variant="caption"
              color="text.secondary"
              component="div"
            >
              dès {formatPeriod(contract.amountsApplyFrom!)}
            </Typography>
          )}
        </>
      ),
    },
    {
      id: "startDate",
      header: "Début",
      width: 110,
      render: (contract) => formatShortDate(contract.startDate),
    },
    {
      id: "endDate",
      header: "Fin",
      width: 110,
      render: (contract) => formatShortDate(contract.endDate),
    },
    {
      id: "status",
      header: "Statut",
      width: 180,
      render: (contract) => {
        if (hasEnded(contract)) return <StatusChip label="Terminé" />;
        if (!contract.tenantId) {
          return <StatusChip label="Invitation en attente" tone="warning" />;
        }
        return isCurrent(contract) ? (
          <StatusChip label="Actif" tone="success" />
        ) : (
          <StatusChip label="À venir" tone="info" />
        );
      },
    },
  ];

  return (
    <DataTable
      columns={columns}
      rows={contracts}
      getRowId={(contract) => contract.id!}
      isLoading={isLoading}
      renderActions={(contract) => (
        <ContractActions contract={contract} onMutate={onMutate} />
      )}
    />
  );
}
