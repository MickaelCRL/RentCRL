import { Box, Paper, Typography } from "@mui/material";
import Rent from "../../model/Rent";
import { layout } from "../../theme";
import { formatCurrency, formatPeriod } from "../../utils/format";
import StatusChip, { StatusTone } from "../ui/StatusChip";

const reasonLabels: Record<Rent["reason"], string> = {
  Initial: "Loyer de départ",
  Revision: "Changement de loyer",
  HousingAidChange: "Changement de l'aide CAF",
  Correction: "Correction",
};

const statusDisplay: Record<
  Rent["status"],
  { label: string; tone: StatusTone }
> = {
  Upcoming: { label: "À venir", tone: "info" },
  Current: { label: "En cours", tone: "success" },
  Past: { label: "Passé", tone: "neutral" },
};

interface RentHistoryProps {
  rents: Rent[];
}

function RentHistory({ rents }: RentHistoryProps) {
  return (
    <Paper
      sx={{ maxWidth: layout.formMaxWidth, p: { xs: 2, sm: 3 }, mt: 2 }}
      component="section"
    >
      <Typography variant="subtitle1">Historique du loyer</Typography>
      {[...rents].reverse().map((rent) => {
        const { label, tone } = statusDisplay[rent.status];

        return (
          <Box
            key={rent.id}
            sx={{
              display: "flex",
              alignItems: "center",
              justifyContent: "space-between",
              gap: 2,
              py: 1.5,
              borderBottom: 1,
              borderColor: "divider",
              "&:last-of-type": { borderBottom: 0, pb: 0 },
            }}
          >
            <Box>
              <Typography variant="body1">
                À partir de {formatPeriod(rent.effectiveFrom)}
              </Typography>
              <Typography variant="body2" color="text.secondary">
                {reasonLabels[rent.reason]}
              </Typography>
            </Box>
            <Box sx={{ ml: "auto", textAlign: "right" }}>
              <Typography variant="body1">
                {formatCurrency(rent.amount)} + {formatCurrency(rent.charges)}{" "}
                de charges
              </Typography>
              {rent.familyAllowanceFundAmount > 0 && (
                <Typography variant="body2" color="text.secondary">
                  dont {formatCurrency(rent.familyAllowanceFundAmount)} versés
                  par la CAF
                </Typography>
              )}
            </Box>
            <Box sx={{ width: 72, textAlign: "right" }}>
              <StatusChip label={label} tone={tone} />
            </Box>
          </Box>
        );
      })}
    </Paper>
  );
}

export default RentHistory;
