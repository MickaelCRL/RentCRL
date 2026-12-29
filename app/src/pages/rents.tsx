import ChevronLeftIcon from "@mui/icons-material/ChevronLeft";
import ChevronRightIcon from "@mui/icons-material/ChevronRight";
import CheckCircleOutlineIcon from "@mui/icons-material/CheckCircleOutline";
import EuroOutlinedIcon from "@mui/icons-material/EuroOutlined";
import ReceiptLongOutlinedIcon from "@mui/icons-material/ReceiptLongOutlined";
import WarningAmberOutlinedIcon from "@mui/icons-material/WarningAmberOutlined";
import { Box, Button, IconButton, Tooltip, Typography } from "@mui/material";
import { Link, useSearchParams } from "react-router-dom";
import StatCard from "../components/dashboard/StatCard";
import RentsTable from "../components/rents/RentsTable";
import EmptyState from "../components/ui/EmptyState";
import ErrorState from "../components/ui/ErrorState";
import PageHeader from "../components/ui/PageHeader";
import { useUserContext } from "../contexts/UserContext";
import useOwnerRents from "../services/rents/useOwnerRents";
import {
  formatCurrency,
  formatPeriod,
  getPeriod,
  shiftPeriod,
} from "../utils/format";

function Rents() {
  const { userContext } = useUserContext();
  const [searchParams, setSearchParams] = useSearchParams();
  const requestedPeriod = searchParams.get("period") ?? "";
  const period = /^\d{4}-(0[1-9]|1[0-2])$/.test(requestedPeriod)
    ? requestedPeriod
    : getPeriod();
  const setPeriod = (value: string) =>
    setSearchParams({ period: value }, { replace: true });
  const { rents, isLoading, isError, mutate } = useOwnerRents(
    userContext?.id,
    period,
  );

  const expected = (rents ?? []).reduce((sum, r) => sum + r.total, 0);
  const received = (rents ?? [])
    .filter((r) => r.status === "Paid")
    .reduce((sum, r) => sum + r.total, 0);
  const lateCount = (rents ?? []).filter((r) => r.status === "Late").length;

  const monthSelector = (
    <Box sx={{ display: "flex", alignItems: "center", gap: 0.5 }}>
      <Tooltip title="Mois précédent">
        <IconButton
          size="small"
          onClick={() => setPeriod(shiftPeriod(period, -1))}
        >
          <ChevronLeftIcon />
        </IconButton>
      </Tooltip>
      <Typography
        variant="subtitle1"
        sx={{
          minWidth: 130,
          textAlign: "center",
          fontWeight: 600,
          textTransform: "capitalize",
        }}
      >
        {formatPeriod(period)}
      </Typography>
      <Tooltip title="Mois suivant">
        <IconButton
          size="small"
          onClick={() => setPeriod(shiftPeriod(period, 1))}
        >
          <ChevronRightIcon />
        </IconButton>
      </Tooltip>
    </Box>
  );

  const renderContent = () => {
    if (isError) return <ErrorState onRetry={() => mutate()} />;

    if (!isLoading && (!rents || rents.length === 0)) {
      return (
        <EmptyState
          icon={<ReceiptLongOutlinedIcon />}
          title="Aucun loyer à suivre ce mois-ci"
          description="Les loyers apparaissent ici pour les baux en cours dont le locataire a accepté l'invitation."
          action={
            <Button variant="outlined" component={Link} to="/contracts">
              Voir les baux
            </Button>
          }
        />
      );
    }

    return (
      <>
        <Box
          sx={{
            display: "grid",
            gap: 2,
            gridTemplateColumns: { xs: "1fr", sm: "repeat(3, 1fr)" },
            mb: 3,
          }}
        >
          <StatCard
            label="Attendu"
            value={formatCurrency(expected)}
            icon={<EuroOutlinedIcon />}
            isLoading={isLoading}
          />
          <StatCard
            label="Encaissé"
            value={formatCurrency(received)}
            icon={<CheckCircleOutlineIcon />}
            isLoading={isLoading}
          />
          <StatCard
            label="En retard"
            value={lateCount}
            icon={<WarningAmberOutlinedIcon />}
            isLoading={isLoading}
          />
        </Box>
        <RentsTable
          rents={rents ?? []}
          isLoading={isLoading}
          onMutate={() => mutate()}
        />
      </>
    );
  };

  return (
    <>
      <PageHeader
        title="Loyers"
        description="Suivez les paiements du mois et délivrez les quittances à vos locataires."
        actions={monthSelector}
      />
      {renderContent()}
    </>
  );
}

export default Rents;
