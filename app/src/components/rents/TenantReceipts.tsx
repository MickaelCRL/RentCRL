import FileDownloadOutlinedIcon from "@mui/icons-material/FileDownloadOutlined";
import ReceiptLongOutlinedIcon from "@mui/icons-material/ReceiptLongOutlined";
import {
  Box,
  Button,
  CircularProgress,
  Divider,
  Paper,
  Skeleton,
  Typography,
} from "@mui/material";
import { Fragment, useState } from "react";
import { useNotification } from "../../contexts/NotificationContext";
import { useUserContext } from "../../contexts/UserContext";
import TenantRentPayment from "../../model/TenantRentPayment";
import { downloadTenantReceiptAsync } from "../../services/rents/rentServices";
import useTenantRentPayments from "../../services/rents/useTenantRentPayments";
import { formatCurrency, formatDate, formatPeriod } from "../../utils/format";
import ErrorState from "../ui/ErrorState";

// Mobile-first list: one line per month, full-width download button on phones
function TenantReceipts() {
  const { userContext } = useUserContext();
  const { notify } = useNotification();
  const { payments, isLoading, isError, mutate } = useTenantRentPayments(
    userContext?.id,
  );
  const [downloadingId, setDownloadingId] = useState<string>();

  const handleDownload = async (payment: TenantRentPayment) => {
    if (!userContext?.id) return;

    setDownloadingId(payment.rentPaymentId);
    try {
      await downloadTenantReceiptAsync(
        userContext.id,
        payment.rentPaymentId,
        payment.period,
      );
    } catch {
      notify("La quittance n'a pas pu être téléchargée.", "error");
    } finally {
      setDownloadingId(undefined);
    }
  };

  const renderContent = () => {
    if (isError) return <ErrorState onRetry={() => mutate()} />;
    if (isLoading) return <Skeleton variant="rounded" height={120} />;

    if (!payments || payments.length === 0) {
      return (
        <Box sx={{ py: 4, textAlign: "center", color: "text.secondary" }}>
          <ReceiptLongOutlinedIcon
            sx={{ fontSize: 40, color: "text.disabled", mb: 1 }}
          />
          <Typography variant="body2">
            Vos quittances apparaîtront ici dès que votre propriétaire aura
            enregistré le paiement d'un loyer.
          </Typography>
        </Box>
      );
    }

    return payments.map((payment, index) => (
      <Fragment key={payment.rentPaymentId}>
        {index > 0 && <Divider />}
        <Box
          sx={{
            display: "flex",
            flexDirection: { xs: "column", sm: "row" },
            alignItems: { xs: "stretch", sm: "center" },
            gap: 1.5,
            py: 2,
          }}
        >
          <Box sx={{ flexGrow: 1, minWidth: 0 }}>
            <Typography
              variant="subtitle2"
              sx={{ textTransform: "capitalize" }}
            >
              {formatPeriod(payment.period)}
            </Typography>
            <Typography variant="body2" color="text.secondary">
              {formatCurrency(payment.total)} · payé le{" "}
              {formatDate(payment.paidAt)}
              {payment.familyAllowanceFundAmount > 0 &&
                ` · dont ${formatCurrency(payment.familyAllowanceFundAmount)} de CAF`}
            </Typography>
          </Box>
          <Button
            variant="outlined"
            size="small"
            startIcon={
              downloadingId === payment.rentPaymentId ? (
                <CircularProgress size={16} />
              ) : (
                <FileDownloadOutlinedIcon />
              )
            }
            disabled={!!downloadingId}
            onClick={() => handleDownload(payment)}
            sx={{ flexShrink: 0 }}
          >
            Télécharger
          </Button>
        </Box>
      </Fragment>
    ));
  };

  return (
    <Paper sx={{ p: { xs: 2, sm: 3 } }}>
      <Typography variant="overline" color="text.secondary">
        Mes quittances
      </Typography>
      {renderContent()}
    </Paper>
  );
}

export default TenantReceipts;
