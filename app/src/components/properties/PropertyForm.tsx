import { InputAdornment, TextField } from "@mui/material";
import { useState } from "react";
import Address from "../../model/Address";
import Property from "../../model/Property";
import { emptyAddress, isAddressComplete } from "../../utils/address";
import AddressFields from "../ui/AddressFields";
import { FormCard, FormSection } from "../ui/FormCard";

interface PropertyFormProps {
  initialProperty?: Property;
  submitLabel: string;
  onSubmit: (property: Property) => Promise<void>;
  onCancel: () => void;
}

// Shared by the create and edit pages (they previously duplicated ~150 lines).
function PropertyForm({
  initialProperty,
  submitLabel,
  onSubmit,
  onCancel,
}: PropertyFormProps) {
  const [name, setName] = useState(initialProperty?.name ?? "");
  const [surface, setSurface] = useState(
    initialProperty?.surface ? String(initialProperty.surface) : "",
  );
  const [address, setAddress] = useState<Address>({
    ...emptyAddress,
    ...initialProperty?.address,
  });
  const [isSubmitting, setIsSubmitting] = useState(false);

  const isValid =
    name.trim() !== "" && Number(surface) > 0 && isAddressComplete(address);

  const handleSubmit = async () => {
    setIsSubmitting(true);
    try {
      await onSubmit({
        ...initialProperty,
        name: name.trim(),
        surface: Number(surface),
        address,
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
      <FormSection title="Informations">
        <TextField
          label="Nom du bien"
          placeholder="Ex : Studio rue de Paris"
          value={name}
          onChange={(e) => setName(e.target.value)}
          required
        />
        <TextField
          label="Surface"
          type="number"
          value={surface}
          onChange={(e) => setSurface(e.target.value)}
          required
          slotProps={{
            input: {
              endAdornment: <InputAdornment position="end">m²</InputAdornment>,
            },
            htmlInput: { min: 1 },
          }}
          sx={{ maxWidth: { sm: 240 } }}
        />
      </FormSection>

      <FormSection title="Adresse">
        <AddressFields address={address} onChange={setAddress} />
      </FormSection>
    </FormCard>
  );
}

export default PropertyForm;
