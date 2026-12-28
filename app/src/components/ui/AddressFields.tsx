import { TextField } from "@mui/material";
import Address from "../../model/Address";
import { FormRow } from "./FormCard";

interface AddressFieldsProps {
  address: Address;
  onChange: (address: Address) => void;
}

function AddressFields({ address, onChange }: AddressFieldsProps) {
  const handleChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const { name, value } = e.target;
    onChange({ ...address, [name]: value });
  };

  return (
    <>
      <TextField
        label="Adresse"
        name="line1"
        value={address.line1 ?? ""}
        onChange={handleChange}
        required
      />
      <TextField
        label="Complément d'adresse"
        name="line2"
        value={address.line2 ?? ""}
        onChange={handleChange}
      />
      <FormRow>
        <TextField
          label="Code postal"
          name="postalCode"
          value={address.postalCode ?? ""}
          onChange={handleChange}
          required
        />
        <TextField
          label="Ville"
          name="city"
          value={address.city ?? ""}
          onChange={handleChange}
          required
        />
      </FormRow>
      <TextField
        label="Pays"
        name="country"
        value={address.country ?? ""}
        onChange={handleChange}
        required
      />
    </>
  );
}

export default AddressFields;
