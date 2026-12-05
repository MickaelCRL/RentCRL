import Property from "../../model/Property";
import DataTable, { DataTableColumn } from "../ui/DataTable";
import StatusChip from "../ui/StatusChip";
import PropertyActions from "./PropertyActions";

interface PropertiesTableProps {
  properties: Property[];
  isLoading?: boolean;
  onMutate: () => void;
}

const columns: DataTableColumn<Property>[] = [
  {
    id: "name",
    header: "Nom du bien",
    isPrimary: true,
    render: (property) => property.name || "—",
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
      property.status === "Loué" ? (
        <StatusChip label="Loué" tone="success" />
      ) : (
        <StatusChip label={property.status || "Vacant"} />
      ),
  },
];

export default function PropertiesTable({
  properties,
  isLoading,
  onMutate,
}: PropertiesTableProps) {
  return (
    <DataTable
      columns={columns}
      rows={properties}
      getRowId={(property) => property.id!}
      isLoading={isLoading}
      renderActions={(property) => (
        <PropertyActions property={property} onDeleted={onMutate} />
      )}
    />
  );
}
