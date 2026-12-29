import AddIcon from "@mui/icons-material/Add";
import CheckCircleOutlineIcon from "@mui/icons-material/CheckCircleOutline";
import EuroOutlinedIcon from "@mui/icons-material/EuroOutlined";
import HomeWorkOutlinedIcon from "@mui/icons-material/HomeWorkOutlined";
import WarningAmberOutlinedIcon from "@mui/icons-material/WarningAmberOutlined";
import { Alert, Box, Button, Stack } from "@mui/material";
import { Link } from "react-router-dom";
import { useUserContext } from "../../contexts/UserContext";
import RentLine from "../../model/RentLine";
import useContracts from "../../services/contracts/useContracts";
import useProperties from "../../services/properties/useProperties";
import useOwnerRents from "../../services/rents/useOwnerRents";
import useUnpaidRents from "../../services/rents/useUnpaidRents";
import { hasEnded, isCurrent } from "../../utils/contracts";
import { formatCurrency, getPeriod } from "../../utils/format";
import { getRemainingAmount } from "../../utils/rents";
import ErrorState from "../ui/ErrorState";
import PageHeader from "../ui/PageHeader";
import StatCard from "./StatCard";
import UnpaidRentsAlert from "./UnpaidRentsAlert";

function getRentLabel(rent: RentLine) {
  return `${rent.tenantFirstName} ${rent.tenantLastName} (${rent.propertyName})`;
}

function OwnerDashboard() {
  const { userContext } = useUserContext();
  const period = getPeriod();
  const {
    properties,
    isLoading: isPropertiesLoading,
    isError: isPropertiesError,
    mutate: mutateProperties,
  } = useProperties(userContext?.id);
  const {
    contracts,
    isLoading: isContractsLoading,
    isError: isContractsError,
    mutate: mutateContracts,
  } = useContracts(userContext?.id);
  const {
    rents,
    isLoading: isRentsLoading,
    isError: isRentsError,
    mutate: mutateRents,
  } = useOwnerRents(userContext?.id, period);
  const {
    unpaidRents,
    isLoading: isUnpaidLoading,
    isError: isUnpaidError,
    mutate: mutateUnpaid,
  } = useUnpaidRents(userContext?.id);

  const isLoading = isPropertiesLoading || isContractsLoading;
  const isError =
    isPropertiesError || isContractsError || isRentsError || isUnpaidError;

  const propertyCount = properties?.length ?? 0;
  const rentedCount = (properties ?? []).filter((p) =>
    contracts?.some((c) => c.propertyId === p.id && isCurrent(c)),
  ).length;
  const vacantCount = propertyCount - rentedCount;
  const pendingContracts = (contracts ?? []).filter(
    (c) => !c.tenantId && !hasEnded(c),
  );

  const sumTotals = (lines: typeof rents = []) =>
    lines.reduce((sum, r) => sum + r.total, 0);
  const lateRents = (unpaidRents ?? []).filter((r) => r.status === "Late");
  const missingHousingAids = (unpaidRents ?? []).filter(
    (r) => r.status === "WaitingForHousingAid" && r.period < period,
  );
  const lateAmount = lateRents.reduce(
    (sum, r) => sum + getRemainingAmount(r),
    0,
  );
  const paidRents = (rents ?? []).filter((r) => r.status === "Paid");
  const deliveredRents = paidRents.filter((r) => r.receiptDeliveredAt);
  const undeliveredRents = paidRents.filter(
    (r) => !r.receiptDeliveredAt && r.isElectronicReceiptAccepted,
  );
  const receivedAmount = sumTotals(paidRents);

  const handleRetry = () => {
    mutateProperties();
    mutateContracts();
    mutateRents();
    mutateUnpaid();
  };

  return (
    <>
      <PageHeader
        title={`Bonjour ${userContext?.firstName ?? ""}`}
        description="Vue d'ensemble de votre activité locative."
        actions={
          <Button
            variant="contained"
            startIcon={<AddIcon />}
            component={Link}
            to="/contracts/new"
          >
            Créer un bail
          </Button>
        }
      />

      {isError && (
        <Box sx={{ mb: 3 }}>
          <ErrorState
            message="Certaines données n'ont pas pu être chargées : les chiffres ci-dessous peuvent être incomplets."
            onRetry={handleRetry}
          />
        </Box>
      )}

      <Box
        sx={{
          display: "grid",
          gridTemplateColumns: {
            xs: "1fr",
            sm: "repeat(2, minmax(0, 1fr))",
            lg: "repeat(4, minmax(0, 1fr))",
          },
          gap: 2,
          mb: 3,
        }}
      >
        <StatCard
          label="Biens loués"
          value={`${rentedCount} / ${propertyCount}`}
          icon={<HomeWorkOutlinedIcon />}
          isLoading={isLoading}
        />
        <StatCard
          label="Attendu ce mois-ci"
          value={formatCurrency(sumTotals(rents))}
          icon={<EuroOutlinedIcon />}
          isLoading={isRentsLoading}
        />
        <StatCard
          label="Encaissé ce mois-ci"
          value={formatCurrency(receivedAmount)}
          icon={<CheckCircleOutlineIcon />}
          isLoading={isRentsLoading}
        />
        <StatCard
          label="Total en retard"
          value={formatCurrency(lateAmount)}
          icon={<WarningAmberOutlinedIcon />}
          isLoading={isUnpaidLoading}
        />
      </Box>

      {!isError && (
        <Stack spacing={1.5}>
          <UnpaidRentsAlert title="Loyers en retard" rents={lateRents} />
          <UnpaidRentsAlert
            title="Aide de la CAF toujours attendue"
            rents={missingHousingAids}
          />
          {undeliveredRents.length > 0 && (
            <Alert
              severity="warning"
              action={
                <Button
                  color="inherit"
                  size="small"
                  component={Link}
                  to="/rents"
                >
                  Voir les loyers
                </Button>
              }
            >
              {undeliveredRents.length === 1
                ? `Loyer reçu de ${getRentLabel(undeliveredRents[0])} : la quittance est à envoyer.`
                : `${undeliveredRents.length} loyers reçus ce mois-ci : les quittances sont à envoyer.`}
            </Alert>
          )}
          {deliveredRents.length > 0 && (
            <Alert
              severity="success"
              action={
                <Button
                  color="inherit"
                  size="small"
                  component={Link}
                  to="/rents"
                >
                  Voir les loyers
                </Button>
              }
            >
              {deliveredRents.length === 1
                ? `Loyer reçu de ${getRentLabel(deliveredRents[0])} : le locataire a sa quittance.`
                : `${deliveredRents.length} loyers reçus ce mois-ci : les locataires ont leur quittance.`}
            </Alert>
          )}
          {!isLoading && pendingContracts.length > 0 && (
            <Alert
              severity="info"
              action={
                <Button
                  color="inherit"
                  size="small"
                  component={Link}
                  to="/contracts"
                >
                  Voir les baux
                </Button>
              }
            >
              {pendingContracts.length === 1
                ? "Un locataire n'a pas encore accepté son invitation."
                : `${pendingContracts.length} locataires n'ont pas encore accepté leur invitation.`}
            </Alert>
          )}
          {!isLoading && vacantCount > 0 && (
            <Alert
              severity="info"
              action={
                <Button
                  color="inherit"
                  size="small"
                  component={Link}
                  to="/properties"
                >
                  Voir les biens
                </Button>
              }
            >
              {vacantCount === 1
                ? "Un de vos biens est vacant."
                : `${vacantCount} de vos biens sont vacants.`}
            </Alert>
          )}
        </Stack>
      )}
    </>
  );
}

export default OwnerDashboard;
