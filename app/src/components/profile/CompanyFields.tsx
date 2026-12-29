import { MenuItem, TextField } from "@mui/material";
import { CompanyValues, isSirenValid } from "../../utils/company";
import { FormRow } from "../ui/FormCard";

interface CompanyFieldsProps {
  values: CompanyValues;
  onChange: (values: CompanyValues) => void;
  isLocked?: boolean;
  helperText?: string;
}

function CompanyFields({
  values,
  onChange,
  isLocked = false,
  helperText,
}: CompanyFieldsProps) {
  const hasSirenError = values.siren !== "" && !isSirenValid(values.siren);

  return (
    <>
      <TextField
        label="Vous louez en tant que"
        select
        value={values.isCompany ? "company" : "person"}
        onChange={(e) =>
          onChange({ ...values, isCompany: e.target.value === "company" })
        }
        helperText={helperText}
        disabled={isLocked}
      >
        <MenuItem value="person">Particulier</MenuItem>
        <MenuItem value="company">Société (SCI, SARL…)</MenuItem>
      </TextField>
      {values.isCompany && (
        <>
          <FormRow>
            <TextField
              label="Nom de la société"
              value={values.companyName}
              onChange={(e) =>
                onChange({ ...values, companyName: e.target.value })
              }
              helperText="Tel qu'il figure sur le Kbis."
              disabled={isLocked}
              required
            />
            <TextField
              label="SIREN"
              value={values.siren}
              // People often paste it as "123 456 789"
              onChange={(e) =>
                onChange({
                  ...values,
                  siren: e.target.value.replace(/\s/g, ""),
                })
              }
              error={hasSirenError}
              helperText={
                hasSirenError ? "Le SIREN comporte 9 chiffres." : "9 chiffres"
              }
              disabled={isLocked}
              required
            />
          </FormRow>
          <TextField
            label="Ville du RCS"
            value={values.tradeRegisterCity}
            onChange={(e) =>
              onChange({ ...values, tradeRegisterCity: e.target.value })
            }
            helperText="Sur le Kbis, après « R.C.S. », par exemple Lyon. Elle figure sur les quittances avec le SIREN."
            required
          />
        </>
      )}
    </>
  );
}

export default CompanyFields;
