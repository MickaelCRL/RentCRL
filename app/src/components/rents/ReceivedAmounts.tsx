import { Box, Typography } from "@mui/material";
import RentLine from "../../model/RentLine";
import { formatCurrency } from "../../utils/format";

// Who has already paid while the rent is incomplete, and who is still expected
function ReceivedAmounts({ rent }: { rent: RentLine }) {
  const hasReceived = rent.receivedTenantAmount + rent.receivedHousingAid > 0;
  if (rent.paidAt || !hasReceived) return null;

  return (
    <Box sx={{ mt: 0.5, whiteSpace: "normal" }}>
      {(rent.familyAllowanceFundAmount > 0 || rent.receivedHousingAid > 0) && (
        <PayerLine
          payer="CAF"
          received={rent.receivedHousingAid}
          expected={rent.familyAllowanceFundAmount}
        />
      )}
      <PayerLine
        payer="Locataire"
        received={rent.receivedTenantAmount}
        expected={rent.tenantAmount}
      />
    </Box>
  );
}

interface PayerLineProps {
  payer: string;
  received: number;
  expected: number;
}

function PayerLine({ payer, received, expected }: PayerLineProps) {
  const isComplete = received >= expected;

  const getLabel = () => {
    if (isComplete) return `${formatCurrency(received)} reçus`;
    if (received > 0)
      return `${formatCurrency(received)} reçus sur ${formatCurrency(expected)}`;
    return `${formatCurrency(expected)} attendus`;
  };

  return (
    <Typography
      variant="caption"
      component="div"
      color={isComplete ? "success.main" : "text.secondary"}
    >
      {payer} : {getLabel()}
    </Typography>
  );
}

export default ReceivedAmounts;
