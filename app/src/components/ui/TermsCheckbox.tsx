import { Checkbox, FormControlLabel, Link, Typography } from "@mui/material";
import { Link as RouterLink } from "react-router-dom";

interface TermsCheckboxProps {
  isChecked: boolean;
  onChange: (isChecked: boolean) => void;
}

// Electronic receipts are written next to the box, not only in the terms:
// the law requires an express agreement
function TermsCheckbox({ isChecked, onChange }: TermsCheckboxProps) {
  return (
    <FormControlLabel
      sx={{ alignItems: "flex-start", mr: 0 }}
      control={
        <Checkbox
          checked={isChecked}
          onChange={(e) => onChange(e.target.checked)}
          sx={{ pt: 0 }}
        />
      }
      label={
        <Typography variant="body2">
          J'accepte les{" "}
          <Link component={RouterLink} to="/terms" target="_blank">
            conditions d'utilisation
          </Link>
          , et de recevoir mes quittances de loyer par voie électronique : par
          email et dans mon espace RentCRL.
        </Typography>
      }
    />
  );
}

export default TermsCheckbox;
