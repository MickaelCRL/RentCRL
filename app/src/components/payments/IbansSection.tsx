import { Paper, Stack, Typography } from "@mui/material";
import PaymentAccount, { ContractIban } from "../../model/PaymentAccount";
import DataTable, { DataTableColumn } from "../ui/DataTable";
import IbanValue from "./IbanValue";

const columns: DataTableColumn<ContractIban>[] = [
  {
    id: "property",
    header: "Bien",
    isPrimary: true,
    render: (row) => row.propertyName || "Bien supprimé",
  },
  {
    id: "tenant",
    header: "Locataire",
    render: (row) => row.tenantEmail,
  },
  {
    id: "iban",
    header: "IBAN à lui communiquer",
    render: (row) => <IbanValue iban={row.virtualIban.iban} />,
  },
];

function IbansSection({ account }: { account: PaymentAccount }) {
  const cafIban = account.familyAllowanceFundIban;

  return (
    <Stack spacing={2}>
      <Typography variant="h6">IBAN de vos locataires</Typography>
      {account.contractIbans.length > 0 ? (
        <DataTable
          columns={columns}
          rows={account.contractIbans}
          getRowId={(row) => row.contractId}
        />
      ) : (
        <Typography variant="body2" color="text.secondary">
          Un IBAN sera créé pour chaque bail en cours.
        </Typography>
      )}

      {cafIban && (
        <Paper sx={{ p: { xs: 2, sm: 3 } }}>
          <Typography variant="subtitle1">IBAN pour la CAF</Typography>
          <Typography variant="body2" color="text.secondary" sx={{ mb: 1 }}>
            À transmettre à la CAF si elle vous verse directement l'aide au
            logement. Le même IBAN sert pour tous vos locataires.
          </Typography>
          <IbanValue iban={cafIban.iban} />
          <Typography variant="caption" color="text.secondary" component="div">
            BIC {cafIban.bic} · Titulaire {cafIban.accountHolderName}
          </Typography>
        </Paper>
      )}
    </Stack>
  );
}

export default IbansSection;
