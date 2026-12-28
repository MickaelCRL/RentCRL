import EmailOutlinedIcon from "@mui/icons-material/EmailOutlined";
import HomeOutlinedIcon from "@mui/icons-material/HomeOutlined";
import PhoneOutlinedIcon from "@mui/icons-material/PhoneOutlined";
import {
  Box,
  Divider,
  Link,
  Paper,
  Skeleton,
  Stack,
  Typography,
} from "@mui/material";
import { ReactNode } from "react";
import { useUserContext } from "../../contexts/UserContext";
import Address from "../../model/Address";
import TenantContract from "../../model/TenantContract";
import useTenantContracts from "../../services/contracts/useTenantContracts";
import { formatCurrency, formatDate } from "../../utils/format";
import TenantReceipts from "../rents/TenantReceipts";
import EmptyState from "../ui/EmptyState";
import ErrorState from "../ui/ErrorState";
import PageHeader from "../ui/PageHeader";

function formatAddress(address?: Address) {
  if (!address) return "—";
  return [
    address.line1,
    address.line2,
    `${address.postalCode ?? ""} ${address.city ?? ""}`.trim(),
  ]
    .filter(Boolean)
    .join(", ");
}

// Tenants mostly open the app from the invitation email on a phone:
// cards stack on mobile and sit side by side from md.
function TenantDashboard() {
  const { userContext } = useUserContext();
  const { contracts, isLoading, isError, mutate } = useTenantContracts(
    userContext?.id,
  );

  const renderContent = () => {
    if (isError) return <ErrorState onRetry={() => mutate()} />;

    if (isLoading) {
      return <Skeleton variant="rounded" height={240} />;
    }

    if (!contracts || contracts.length === 0) {
      return (
        <EmptyState
          icon={<HomeOutlinedIcon />}
          title="Aucun bail rattaché à votre compte"
          description="Ouvrez le lien d'invitation reçu par email de la part de votre propriétaire pour accéder à votre bail."
        />
      );
    }

    return (
      <Stack spacing={3}>
        {contracts.map((contract) => (
          <TenantContractSection
            key={contract.contractId}
            contract={contract}
          />
        ))}
        <TenantReceipts />
      </Stack>
    );
  };

  return (
    <>
      <PageHeader title={`Bonjour ${userContext?.firstName ?? ""}`} />
      {renderContent()}
    </>
  );
}

function TenantContractSection({ contract }: { contract: TenantContract }) {
  const totalRent = contract.rent + contract.charges;
  const remainingRent = totalRent - contract.familyAllowanceFundAmount;

  return (
    <Box
      sx={{
        display: "grid",
        gap: 2,
        gridTemplateColumns: { xs: "1fr", md: "2fr 1fr" },
        alignItems: "start",
      }}
    >
      <Paper sx={{ p: { xs: 2, sm: 3 } }}>
        <Typography variant="overline" color="text.secondary">
          Mon logement
        </Typography>
        <Typography variant="h6">{contract.propertyName}</Typography>
        <Typography variant="body2" color="text.secondary">
          {formatAddress(contract.propertyAddress)}
        </Typography>

        <Box
          sx={{
            display: "grid",
            gap: 2,
            gridTemplateColumns: { xs: "1fr", sm: "repeat(3, 1fr)" },
            my: 3,
          }}
        >
          <Amount label="Reste à charge" value={remainingRent} isHighlighted />
          <Amount label="Loyer charges comprises" value={totalRent} />
          <Amount label="Aide CAF" value={contract.familyAllowanceFundAmount} />
        </Box>

        <Divider sx={{ mb: 2 }} />

        <Stack spacing={1}>
          <InfoRow
            label="Loyer hors charges"
            value={formatCurrency(contract.rent)}
          />
          <InfoRow
            label="Provision pour charges"
            value={formatCurrency(contract.charges)}
          />
          <InfoRow
            label="Début du bail"
            value={formatDate(contract.startDate)}
          />
          <InfoRow
            label="Fin du bail"
            value={
              contract.endDate
                ? formatDate(contract.endDate)
                : "Sans date de fin"
            }
          />
          <InfoRow
            label="Dépôt de garantie"
            value={formatCurrency(contract.deposit)}
          />
        </Stack>
      </Paper>

      <Paper sx={{ p: { xs: 2, sm: 3 } }}>
        <Typography variant="overline" color="text.secondary">
          Mon propriétaire
        </Typography>
        <Typography variant="h6" gutterBottom>
          {contract.ownerFirstName} {contract.ownerLastName}
        </Typography>

        <Stack spacing={1.5}>
          <ContactRow icon={<EmailOutlinedIcon fontSize="small" />}>
            <Link href={`mailto:${contract.ownerEmail}`} underline="hover">
              {contract.ownerEmail}
            </Link>
          </ContactRow>
          <ContactRow icon={<PhoneOutlinedIcon fontSize="small" />}>
            <Link href={`tel:${contract.ownerPhoneNumber}`} underline="hover">
              {contract.ownerPhoneNumber}
            </Link>
          </ContactRow>
          <ContactRow icon={<HomeOutlinedIcon fontSize="small" />}>
            <Typography variant="body2">
              {formatAddress(contract.ownerAddress)}
            </Typography>
          </ContactRow>
        </Stack>
      </Paper>
    </Box>
  );
}

function Amount({
  label,
  value,
  isHighlighted = false,
}: {
  label: string;
  value: number;
  isHighlighted?: boolean;
}) {
  return (
    <Box>
      <Typography variant="body2" color="text.secondary">
        {label}
      </Typography>
      <Typography
        variant="h5"
        component="div"
        color={isHighlighted ? "primary.main" : "text.primary"}
        sx={{ fontVariantNumeric: "tabular-nums", fontWeight: 600 }}
      >
        {formatCurrency(value)}
      </Typography>
      {isHighlighted && (
        <Typography variant="caption" color="text.secondary">
          par mois
        </Typography>
      )}
    </Box>
  );
}

function InfoRow({ label, value }: { label: string; value: ReactNode }) {
  return (
    <Box sx={{ display: "flex", justifyContent: "space-between", gap: 2 }}>
      <Typography variant="body2" color="text.secondary">
        {label}
      </Typography>
      <Typography variant="body2" sx={{ textAlign: "right" }}>
        {value}
      </Typography>
    </Box>
  );
}

function ContactRow({
  icon,
  children,
}: {
  icon: ReactNode;
  children: ReactNode;
}) {
  return (
    <Box sx={{ display: "flex", alignItems: "flex-start", gap: 1.5 }}>
      <Box sx={{ color: "text.secondary", display: "flex", pt: 0.25 }}>
        {icon}
      </Box>
      <Box sx={{ minWidth: 0, wordBreak: "break-word" }}>{children}</Box>
    </Box>
  );
}

export default TenantDashboard;
