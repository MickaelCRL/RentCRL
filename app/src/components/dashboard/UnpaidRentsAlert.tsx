import { Alert, AlertTitle, Box, Link as MuiLink } from "@mui/material";
import { Link } from "react-router-dom";
import RentLine from "../../model/RentLine";
import { formatCurrency, formatPeriod } from "../../utils/format";
import { getRemainingAmount } from "../../utils/rents";

interface UnpaidRentsAlertProps {
  title: string;
  rents: RentLine[];
}

// One line per rent, each opening its own month in the rents page
function UnpaidRentsAlert({ title, rents }: UnpaidRentsAlertProps) {
  if (rents.length === 0) return null;

  return (
    <Alert severity="warning">
      <AlertTitle>{title}</AlertTitle>
      <Box component="ul" sx={{ m: 0, pl: 2.5 }}>
        {rents.map((rent) => (
          <li key={`${rent.contractId}-${rent.period}`}>
            <MuiLink
              component={Link}
              to={`/rents?period=${rent.period}`}
              color="inherit"
            >
              {formatPeriod(rent.period)}
            </MuiLink>
            {` : ${rent.tenantFirstName} ${rent.tenantLastName} (${rent.propertyName}), ${formatCurrency(getRemainingAmount(rent))}`}
          </li>
        ))}
      </Box>
    </Alert>
  );
}

export default UnpaidRentsAlert;
