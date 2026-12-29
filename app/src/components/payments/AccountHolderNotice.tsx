import { Alert, Link } from "@mui/material";
import { Link as RouterLink } from "react-router-dom";
import Owner from "../../model/Owner";

// The holder cannot change once the IBANs are issued: the owner checks it before opening the Stripe form
function AccountHolderNotice({ owner }: { owner: Owner }) {
  const isCompany = !!owner.companyName;
  const holder = isCompany
    ? owner.companyName
    : `${owner.firstName} ${owner.lastName}`;

  return (
    <Alert severity="info" sx={{ width: "100%" }}>
      Le compte sera ouvert au nom de <strong>{holder}</strong> (
      {isCompany ? `société, SIREN ${owner.siren}` : "particulier"}). Ce choix
      sera définitif une fois l'encaissement activé.{" "}
      {isCompany
        ? "Ce n'est pas le bon bailleur ?"
        : "Vous louez avec une SCI ou une autre société ?"}{" "}
      <Link component={RouterLink} to="/profile">
        Modifiez d'abord votre profil
      </Link>
      .
    </Alert>
  );
}

export default AccountHolderNotice;
