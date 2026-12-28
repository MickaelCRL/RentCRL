import { Link as MuiLink } from "@mui/material";
import { Link } from "react-router-dom";
import Contract from "../../model/Contract";
import Property from "../../model/Property";
import { isCurrent } from "../../utils/contracts";
import DataTable, { DataTableColumn } from "../ui/DataTable";
import StatusChip from "../ui/StatusChip";
import PropertyActions from "./PropertyActions";

interface PropertiesTableProps {
  properties: Property[];
  contracts: Contract[];
  isLoading?: boolean;
  onMutate: () => void;
}

const getColumns = (contracts: Contract[]): DataTableColumn<Property>[] => [
  {
    id: "name",
    header: "Nom du bien",
    isPrimary: true,
    render: (property) => (
      <MuiLink
        component={Link}
        to={`/properties/${property.id}`}
        underline="hover"
        color="inherit"
        sx={{ fontWeight: 600 }}
      >
        {property.name || "—"}
      </MuiLink>
    ),
  },
  {
    id: "location",
    header: "Emplacement",
    render: (property) =>
      property.address?.city
        ? `${property.address.city} (${property.address.postalCode})`
        : "—",
  },
  {
    id: "surface",
    header: "Surface",
    align: "right",
    width: 120,
    render: (property) => (property.surface ? `${property.surface} m²` : "—"),
  },
  {
    id: "status",
    header: "Statut",
    width: 140,
    render: (property) =>
      contracts.some((c) => c.propertyId === property.id && isCurrent(c)) ? (
        <StatusChip label="Loué" tone="success" />
      ) : (
        <StatusChip label="Vacant" />
      ),
  },
];

export default function PropertiesTable({
  properties,
  contracts,
  isLoading,
  onMutate,
}: PropertiesTableProps) {
  return (
    <DataTable
      columns={getColumns(contracts)}
      rows={properties}
      getRowId={(property) => property.id!}
      isLoading={isLoading}
      renderActions={(property) => (
        <PropertyActions property={property} onDeleted={onMutate} />
      )}
    />
  );
}
