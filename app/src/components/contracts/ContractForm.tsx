import { Alert, InputAdornment, MenuItem, TextField } from "@mui/material";
import { useState } from "react";
import Contract from "../../model/Contract";
import Property from "../../model/Property";
import { getDay } from "../../utils/contracts";
import { formatPeriod, getPeriod } from "../../utils/format";
import { FormCard, FormRow, FormSection } from "../ui/FormCard";

interface ContractFormProps {
  properties: Property[];
  // Editing when provided: property and start date are then read-only
  initialContract?: Contract;
  submitLabel: string;
  onSubmit: (contract: Contract) => Promise<void>;
  onCancel: () => void;
}

type ContractFormValues = Record<
  | "propertyId"
  | "tenantEmail"
  | "rent"
  | "charges"
  | "deposit"
  | "familyAllowanceFundAmount"
  | "startDate"
  | "endDate"
  | "note",
  string
>;

function getInitialValues(
  properties: Property[],
  contract?: Contract,
): ContractFormValues {
  return {
    propertyId:
      contract?.propertyId ??
      (properties.length === 1 ? (properties[0].id ?? "") : ""),
    tenantEmail: contract?.tenantEmail ?? "",
    rent: contract?.rent?.toString() ?? "",
    charges: contract?.charges?.toString() ?? "",
    deposit: contract?.deposit?.toString() ?? "",
    familyAllowanceFundAmount:
      contract?.familyAllowanceFundAmount?.toString() ?? "",
    startDate: getDay(contract?.startDate),
    endDate: getDay(contract?.endDate),
    note: contract?.note ?? "",
  };
}

// One year back to correct a mistake, one year ahead to plan a change
function getApplyFromOptions(contract: Contract) {
  const startPeriod = getDay(contract.startDate).slice(0, 7);
  const periods = Array.from({ length: 25 }, (_, i) => getPeriod(i - 12));
  if (contract.amountsApplyFrom) periods.push(contract.amountsApplyFrom);
  return [...new Set(periods)].filter((p) => p >= startPeriod).sort();
}

const euroAdornment = {
  input: { endAdornment: <InputAdornment position="end">€</InputAdornment> },
  htmlInput: { min: 0, step: "0.01" },
};

// Shared by the create and edit pages
export default function ContractForm({
  properties,
  initialContract,
  submitLabel,
  onSubmit,
  onCancel,
}: ContractFormProps) {
  const [values, setValues] = useState<ContractFormValues>(() =>
    getInitialValues(properties, initialContract),
  );
  const [chosenApplyFrom, setChosenApplyFrom] = useState<string>();
  const [isSubmitting, setIsSubmitting] = useState(false);
  const isEditing = !!initialContract;
  const hasTenant = !!initialContract?.tenantId;

  const handleChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const { name, value } = e.target;
    setValues((previous) => ({ ...previous, [name]: value }));
  };

  const areAmountsChanged =
    isEditing &&
    (Number(values.rent) !== (initialContract.rent ?? 0) ||
      Number(values.charges || 0) !== (initialContract.charges ?? 0) ||
      Number(values.familyAllowanceFundAmount || 0) !==
        (initialContract.familyAllowanceFundAmount ?? 0));
  const lastChange = initialContract?.amountsApplyFrom ?? "";
  const currentPeriod = getPeriod();
  const applyFromOptions = initialContract
    ? getApplyFromOptions(initialContract)
    : [];
  // New amounts never change the past unless the owner chooses an earlier month
  const defaultApplyFrom =
    lastChange > currentPeriod || (lastChange && !areAmountsChanged)
      ? lastChange
      : (applyFromOptions.find((p) => p >= currentPeriod) ?? currentPeriod);
  const applyFrom = chosenApplyFrom ?? defaultApplyFrom;
  const isApplyFromVisible = areAmountsChanged || !!lastChange;

  const isEndDateInvalid =
    !!values.endDate &&
    !!values.startDate &&
    values.endDate <= values.startDate;

  const isValid =
    values.propertyId !== "" &&
    values.tenantEmail.trim() !== "" &&
    Number(values.rent) > 0 &&
    values.startDate !== "" &&
    !isEndDateInvalid;

  const handleSubmit = async () => {
    setIsSubmitting(true);
    try {
      await onSubmit({
        ...initialContract,
        propertyId: values.propertyId,
        tenantEmail: values.tenantEmail.trim(),
        rent: Number(values.rent),
        charges: Number(values.charges || 0),
        deposit: Number(values.deposit || 0),
        familyAllowanceFundAmount: Number(
          values.familyAllowanceFundAmount || 0,
        ),
        amountsApplyFrom: isApplyFromVisible ? applyFrom : undefined,
        startDate: values.startDate,
        endDate: values.endDate || undefined,
        note: values.note.trim(),
      });
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <FormCard
      submitLabel={submitLabel}
      isSubmitting={isSubmitting}
      isSubmitDisabled={!isValid}
      onSubmit={handleSubmit}
      onCancel={onCancel}
    >
      <FormSection title="Logement et locataire">
        <TextField
          select
          label="Bien"
          name="propertyId"
          value={values.propertyId}
          onChange={handleChange}
          disabled={isEditing}
          required
        >
          {properties.map((property) => (
            <MenuItem key={property.id} value={property.id}>
              {property.name}
            </MenuItem>
          ))}
        </TextField>
        <TextField
          label="Email du locataire"
          name="tenantEmail"
          type="email"
          value={values.tenantEmail}
          onChange={handleChange}
          helperText={
            hasTenant
              ? "Le locataire a accepté l'invitation : son email n'est plus modifiable."
              : "L'invitation sera envoyée à cette adresse."
          }
          disabled={hasTenant}
          required
        />
      </FormSection>

      <FormSection title="Montants">
        <FormRow>
          <TextField
            label="Loyer hors charges"
            name="rent"
            type="number"
            value={values.rent}
            onChange={handleChange}
            required
            slotProps={euroAdornment}
          />
          <TextField
            label="Provision pour charges"
            name="charges"
            type="number"
            value={values.charges}
            onChange={handleChange}
            helperText="Montant mensuel, régularisé chaque année."
            slotProps={euroAdornment}
          />
        </FormRow>
        <FormRow>
          <TextField
            label="Aide au logement (CAF)"
            name="familyAllowanceFundAmount"
            type="number"
            value={values.familyAllowanceFundAmount}
            onChange={handleChange}
            helperText="Si elle vous est versée directement (tiers payant)."
            slotProps={euroAdornment}
          />
          <TextField
            label="Dépôt de garantie"
            name="deposit"
            type="number"
            value={values.deposit}
            onChange={handleChange}
            slotProps={euroAdornment}
          />
        </FormRow>
        {isApplyFromVisible && (
          <>
            <TextField
              select
              label="Loyer, charges et CAF applicables à partir de"
              value={applyFrom}
              onChange={(e) => setChosenApplyFrom(e.target.value)}
            >
              {applyFromOptions.map((period) => (
                <MenuItem key={period} value={period}>
                  {formatPeriod(period)}
                </MenuItem>
              ))}
            </TextField>
            <Alert severity="info">
              Les mois précédents gardent les anciens montants. Les loyers déjà
              payés et leurs quittances ne changent pas.
            </Alert>
          </>
        )}
      </FormSection>

      <FormSection title="Durée du bail">
        <FormRow>
          <TextField
            label="Début du bail"
            name="startDate"
            type="date"
            value={values.startDate}
            onChange={handleChange}
            disabled={isEditing}
            required
            slotProps={{ inputLabel: { shrink: true } }}
          />
          <TextField
            label="Fin du bail (optionnel)"
            name="endDate"
            type="date"
            value={values.endDate}
            onChange={handleChange}
            error={isEndDateInvalid}
            helperText={
              isEndDateInvalid ? "La fin doit être après le début." : undefined
            }
            slotProps={{
              inputLabel: { shrink: true },
              htmlInput: { min: values.startDate || undefined },
            }}
          />
        </FormRow>
      </FormSection>

      <FormSection title="Note">
        <TextField
          label="Note (optionnel)"
          name="note"
          value={values.note}
          onChange={handleChange}
          helperText="Visible par vous uniquement."
          multiline
          minRows={2}
        />
      </FormSection>
    </FormCard>
  );
}
