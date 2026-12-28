import { InputAdornment, MenuItem, TextField } from "@mui/material";
import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { useSWRConfig } from "swr";
import { useNotification } from "../../contexts/NotificationContext";
import { useUserContext } from "../../contexts/UserContext";
import Contract from "../../model/Contract";
import Property from "../../model/Property";
import { createContractAsync } from "../../services/contracts/contractServices";
import { FormCard, FormRow, FormSection } from "../ui/FormCard";

interface NewContractFormProps {
  properties: Property[];
}

type ContractFormValues = Record<
  | "propertyId"
  | "tenantEmail"
  | "rent"
  | "charges"
  | "deposit"
  | "familyAllowanceFundAmount"
  | "startDate"
  | "endDate",
  string
>;

const initialValues: ContractFormValues = {
  propertyId: "",
  tenantEmail: "",
  rent: "",
  charges: "",
  deposit: "",
  familyAllowanceFundAmount: "",
  startDate: "",
  endDate: "",
};

const euroAdornment = {
  input: { endAdornment: <InputAdornment position="end">€</InputAdornment> },
  htmlInput: { min: 0, step: "0.01" },
};

export default function NewContractForm({ properties }: NewContractFormProps) {
  const [values, setValues] = useState<ContractFormValues>({
    ...initialValues,
    propertyId: properties.length === 1 ? (properties[0].id ?? "") : "",
  });
  const [isSubmitting, setIsSubmitting] = useState(false);
  const { userContext } = useUserContext();
  const { notify } = useNotification();
  const { mutate } = useSWRConfig();
  const navigate = useNavigate();

  const handleChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const { name, value } = e.target;
    setValues((previous) => ({ ...previous, [name]: value }));
  };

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
    const ownerId = userContext?.id;
    if (!ownerId) return;

    setIsSubmitting(true);
    try {
      const contract: Contract = {
        propertyId: values.propertyId,
        tenantEmail: values.tenantEmail.trim(),
        rent: Number(values.rent),
        charges: Number(values.charges || 0),
        deposit: Number(values.deposit || 0),
        familyAllowanceFundAmount: Number(
          values.familyAllowanceFundAmount || 0,
        ),
        startDate: values.startDate,
        endDate: values.endDate || undefined,
      };

      await createContractAsync(ownerId, contract);
      await mutate(["contracts", ownerId]);
      notify(
        "Bail créé. Vous pouvez maintenant envoyer l'invitation au locataire.",
      );
      navigate("/contracts");
    } catch {
      notify("Le bail n'a pas pu être créé.", "error");
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <FormCard
      submitLabel="Créer le bail"
      isSubmitting={isSubmitting}
      isSubmitDisabled={!isValid}
      onSubmit={handleSubmit}
      onCancel={() => navigate("/contracts")}
    >
      <FormSection title="Logement et locataire">
        <TextField
          select
          label="Bien"
          name="propertyId"
          value={values.propertyId}
          onChange={handleChange}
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
          helperText="L'invitation sera envoyée à cette adresse."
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
      </FormSection>

      <FormSection title="Durée du bail">
        <FormRow>
          <TextField
            label="Début du bail"
            name="startDate"
            type="date"
            value={values.startDate}
            onChange={handleChange}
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
    </FormCard>
  );
}
