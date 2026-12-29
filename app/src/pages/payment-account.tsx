import {
  Button,
  CircularProgress,
  Paper,
  Skeleton,
  Stack,
  Typography,
} from "@mui/material";
import { useState } from "react";
import AccountHolderNotice from "../components/payments/AccountHolderNotice";
import BankTransfersSection from "../components/payments/BankTransfersSection";
import IbansSection from "../components/payments/IbansSection";
import ErrorState from "../components/ui/ErrorState";
import PageHeader from "../components/ui/PageHeader";
import StatusChip, { StatusTone } from "../components/ui/StatusChip";
import { useNotification } from "../contexts/NotificationContext";
import { useUserContext } from "../contexts/UserContext";
import { PaymentAccountStatus } from "../model/PaymentAccount";
import { startOnboardingAsync } from "../services/paymentAccounts/paymentAccountServices";
import usePaymentAccount from "../services/paymentAccounts/usePaymentAccount";
import useOwner from "../services/users/useOwner";
import { layout } from "../theme";

const statusDisplay: Record<
  PaymentAccountStatus,
  { label: string; tone: StatusTone; description: string; action?: string }
> = {
  NotCreated: {
    label: "Non activé",
    tone: "neutral",
    description:
      "Vos locataires et la CAF versent les loyers sur un IBAN dédié. RentCRL détecte chaque virement et l'argent est reversé sur votre compte bancaire habituel. Ouvrez votre compte chez Stripe, notre partenaire de paiement : comptez quelques minutes, avec une pièce d'identité et votre IBAN. Stripe prélève 0,5 % par virement reçu, 5 € au maximum.",
    action: "Activer l'encaissement automatique",
  },
  Incomplete: {
    label: "À compléter",
    tone: "warning",
    description:
      "Stripe attend encore des informations de votre part. Reprenez le formulaire là où vous l'avez laissé.",
    action: "Reprendre le formulaire",
  },
  InReview: {
    label: "En vérification",
    tone: "info",
    description:
      "Vos informations ont bien été envoyées. Stripe les vérifie, vous n'avez rien à faire.",
  },
  Active: {
    label: "Activé",
    tone: "success",
    description:
      "Votre compte est prêt à recevoir les loyers par virement. Ils sont reversés sur votre compte bancaire habituel.",
  },
};

function PaymentAccountPage() {
  const { userContext } = useUserContext();
  const { notify } = useNotification();
  const { paymentAccount, isLoading, isError, mutate } = usePaymentAccount(
    userContext?.id,
  );
  const { owner } = useOwner(userContext?.id);
  const [isRedirecting, setIsRedirecting] = useState(false);

  const handleStart = async () => {
    if (!userContext?.id) return;

    setIsRedirecting(true);
    try {
      window.location.assign(await startOnboardingAsync(userContext.id));
    } catch {
      notify("Le formulaire n'a pas pu être ouvert. Réessayez.", "error");
      setIsRedirecting(false);
    }
  };

  const renderContent = () => {
    if (isError) return <ErrorState onRetry={() => mutate()} />;

    if (isLoading || !paymentAccount) {
      return (
        <Skeleton
          variant="rounded"
          height={200}
          sx={{ maxWidth: layout.formMaxWidth }}
        />
      );
    }

    const { label, tone, description, action } =
      statusDisplay[paymentAccount.status];

    const statusCard = (
      <Paper sx={{ p: { xs: 2, sm: 3 }, maxWidth: layout.formMaxWidth }}>
        <Stack spacing={2} sx={{ alignItems: "flex-start" }}>
          <StatusChip label={label} tone={tone} />
          <Typography variant="body1">{description}</Typography>
          {action && owner && <AccountHolderNotice owner={owner} />}
          {action && (
            <Button
              variant="contained"
              onClick={handleStart}
              disabled={isRedirecting || !owner}
              startIcon={
                isRedirecting ? (
                  <CircularProgress size={16} color="inherit" />
                ) : undefined
              }
            >
              {action}
            </Button>
          )}
        </Stack>
      </Paper>
    );

    if (paymentAccount.status !== "Active") return statusCard;

    return (
      <Stack spacing={4}>
        {statusCard}
        <IbansSection account={paymentAccount} />
        <BankTransfersSection />
      </Stack>
    );
  };

  return (
    <>
      <PageHeader
        title="Encaissement"
        description="Recevez les loyers sans avoir à les pointer vous-même."
      />
      {renderContent()}
    </>
  );
}

export default PaymentAccountPage;
