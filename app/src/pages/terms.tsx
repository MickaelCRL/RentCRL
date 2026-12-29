import { Stack, Typography } from "@mui/material";
import AuthLayout from "../components/layout/AuthLayout";

const sections = [
  {
    title: "1. Le service",
    text: "RentCRL permet à votre propriétaire de suivre la location de votre logement, et à vous de consulter votre bail, de connaître l'IBAN sur lequel payer votre loyer et de récupérer vos quittances. L'utilisation est gratuite pour le locataire. Ces conditions ne modifient pas votre contrat de location.",
  },
  {
    title: "2. Votre compte",
    text: "Vous rejoignez RentCRL sur invitation de votre propriétaire, avec l'adresse email à laquelle il vous a invité. Les informations que vous indiquez doivent être exactes. Gardez vos accès pour vous.",
  },
  {
    title: "3. Vos quittances électroniques",
    text: "En acceptant ces conditions, vous acceptez expressément que votre propriétaire vous transmette vos quittances de loyer par voie électronique, comme le permet l'article 21 de la loi n° 89-462 du 6 juillet 1989. Elles vous sont envoyées par email et restent téléchargeables dans votre espace. Elles sont gratuites. Une quittance est établie lorsque le loyer et les charges du mois sont entièrement réglés.",
  },
  {
    title: "4. Le paiement du loyer",
    text: "Si votre propriétaire a activé l'encaissement, vous payez votre loyer par virement sur l'IBAN affiché dans votre espace. Ce compte est tenu par Stripe, prestataire de paiement, au nom de votre propriétaire. RentCRL ne détient jamais votre argent.",
  },
  {
    title: "5. Vos données",
    text: "Votre nom, votre email, votre téléphone et les paiements de votre loyer sont utilisés pour gérer votre location. Votre propriétaire peut les consulter.",
  },
];

function TermsPage() {
  return (
    <AuthLayout
      title="Conditions d'utilisation pour les locataires"
      subtitle="En vigueur au 29 décembre 2026"
      maxWidth={720}
    >
      <Stack spacing={3}>
        {sections.map((section) => (
          <div key={section.title}>
            <Typography variant="subtitle1" component="h2" gutterBottom>
              {section.title}
            </Typography>
            <Typography variant="body2">{section.text}</Typography>
          </div>
        ))}
      </Stack>
    </AuthLayout>
  );
}

export default TermsPage;
