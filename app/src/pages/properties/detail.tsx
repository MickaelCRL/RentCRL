import AddIcon from "@mui/icons-material/Add";
import EditOutlinedIcon from "@mui/icons-material/EditOutlined";
import { Box, Button, Paper, Skeleton, Stack, Typography } from "@mui/material";
import { Link, useParams } from "react-router-dom";
import ContractsTable from "../../components/contracts/ContractsTable";
import ErrorState from "../../components/ui/ErrorState";
import InfoRow from "../../components/ui/InfoRow";
import PageHeader from "../../components/ui/PageHeader";
import StatusChip from "../../components/ui/StatusChip";
import { useUserContext } from "../../contexts/UserContext";
import useContracts from "../../services/contracts/useContracts";
import useProperty from "../../services/properties/useProperty";
import useTenants from "../../services/tenants/useTenants";
import { formatAddress } from "../../utils/address";
import { isCurrent } from "../../utils/contracts";
import {
  formatCurrency,
  formatDate,
  formatPeriod,
  getPeriod,
} from "../../utils/format";

function PropertyDetailPage() {
  const { id } = useParams();
  const { userContext } = useUserContext();
  const {
    property,
    isLoading: isPropertyLoading,
    isError: isPropertyError,
  } = useProperty(userContext?.id, id);
  const {
    contracts,
    isLoading: isContractsLoading,
    isError: isContractsError,
    mutate,
  } = useContracts(userContext?.id);
  const { tenants } = useTenants(userContext?.id);

  const propertyContracts = (contracts ?? [])
    .filter((c) => c.propertyId === id)
    .sort((a, b) => (b.startDate ?? "").localeCompare(a.startDate ?? ""));
  const currentContract = propertyContracts.find((c) => isCurrent(c));
  const currentTenant = tenants?.find(
    (t) => t.id === currentContract?.tenantId,
  );

  const renderCurrentLease = () => {
    if (!currentContract) {
      return (
        <Typography variant="body2" color="text.secondary">
          Aucun bail en cours sur ce bien.
        </Typography>
      );
    }

    return (
      <Stack spacing={1}>
        <InfoRow
          label="Locataire"
          value={
            currentTenant
              ? `${currentTenant.firstName} ${currentTenant.lastName}`
              : currentContract.tenantEmail
          }
        />
        <InfoRow
          label="Loyer charges comprises"
          value={
            formatCurrency(
              (currentContract.rent ?? 0) + (currentContract.charges ?? 0),
            ) +
            ((currentContract.amountsApplyFrom ?? "") > getPeriod()
              ? ` (dès ${formatPeriod(currentContract.amountsApplyFrom!)})`
              : "")
          }
        />
        <InfoRow
          label="Début du bail"
          value={formatDate(currentContract.startDate)}
        />
        <InfoRow
          label="Fin du bail"
          value={
            currentContract.endDate
              ? formatDate(currentContract.endDate)
              : "Sans date de fin"
          }
        />
      </Stack>
    );
  };

  const renderContent = () => {
    if (isPropertyLoading || isContractsLoading) {
      return <Skeleton variant="rounded" height={320} />;
    }

    if (isPropertyError || !property) {
      return <ErrorState message="Ce bien est introuvable." />;
    }

    if (isContractsError) return <ErrorState onRetry={() => mutate()} />;

    return (
      <Stack spacing={3}>
        <Box
          sx={{
            display: "grid",
            gap: 2,
            gridTemplateColumns: { xs: "1fr", md: "repeat(2, 1fr)" },
            alignItems: "start",
          }}
        >
          <Paper sx={{ p: { xs: 2, sm: 3 } }}>
            <Typography variant="subtitle1" sx={{ mb: 1.5 }}>
              Le bien
            </Typography>
            <Stack spacing={1}>
              <InfoRow
                label="Statut"
                value={
                  currentContract ? (
                    <StatusChip label="Loué" tone="success" />
                  ) : (
                    <StatusChip label="Vacant" />
                  )
                }
              />
              <InfoRow
                label="Adresse"
                value={formatAddress(property.address)}
              />
              <InfoRow
                label="Surface"
                value={property.surface ? `${property.surface} m²` : "—"}
              />
            </Stack>
          </Paper>
          <Paper sx={{ p: { xs: 2, sm: 3 } }}>
            <Typography variant="subtitle1" sx={{ mb: 1.5 }}>
              Bail en cours
            </Typography>
            {renderCurrentLease()}
          </Paper>
        </Box>

        <Box component="section">
          <Typography variant="subtitle1" sx={{ mb: 1.5 }}>
            Historique des baux
          </Typography>
          {propertyContracts.length > 0 ? (
            <ContractsTable
              contracts={propertyContracts}
              properties={[property]}
              tenants={tenants ?? []}
              onMutate={() => mutate()}
            />
          ) : (
            <Typography variant="body2" color="text.secondary">
              Aucun bail n'a encore été créé pour ce bien.
            </Typography>
          )}
        </Box>
      </Stack>
    );
  };

  return (
    <>
      <PageHeader
        title={property?.name ?? "Bien"}
        breadcrumbs={[
          { label: "Biens", href: "/properties" },
          { label: property?.name ?? "Bien" },
        ]}
        actions={
          property && (
            <>
              <Button
                startIcon={<EditOutlinedIcon />}
                component={Link}
                to={`/properties/${property.id}/edit`}
              >
                Modifier
              </Button>
              {!currentContract && !isContractsLoading && (
                <Button
                  variant="contained"
                  startIcon={<AddIcon />}
                  component={Link}
                  to="/contracts/new"
                >
                  Créer un bail
                </Button>
              )}
            </>
          )
        }
      />
      {renderContent()}
    </>
  );
}

export default PropertyDetailPage;
