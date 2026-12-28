import { TextField } from "@mui/material";
import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { useSWRConfig } from "swr";
import { useNotification } from "../../contexts/NotificationContext";
import { useUserContext } from "../../contexts/UserContext";
import Address from "../../model/Address";
import Regexes from "../../model/Regexes";
import User from "../../model/User";
import { updateTenantAsync } from "../../services/tenants/tenantServices";
import { updateOwnerAsync } from "../../services/users/ownerServices";
import { emptyAddress, isAddressComplete } from "../../utils/address";
import AddressFields from "../ui/AddressFields";
import { FormCard, FormRow, FormSection } from "../ui/FormCard";

interface ProfileFormProps {
  user: User;
  // Owners only: legal address printed on the receipts
  initialAddress?: Address;
}

function ProfileForm({ user, initialAddress }: ProfileFormProps) {
  const { setUserContext } = useUserContext();
  const { notify } = useNotification();
  const { mutate } = useSWRConfig();
  const navigate = useNavigate();

  const isOwner = user.entityType === "Owner";
  const [firstName, setFirstName] = useState(user.firstName ?? "");
  const [lastName, setLastName] = useState(user.lastName ?? "");
  const [phoneNumber, setPhoneNumber] = useState(user.phoneNumber ?? "");
  const [address, setAddress] = useState<Address>({
    ...emptyAddress,
    ...initialAddress,
  });
  const [isSubmitting, setIsSubmitting] = useState(false);

  const isPhoneNumberValid = Regexes.phoneNumber.test(phoneNumber);
  const isValid =
    firstName.trim() !== "" &&
    lastName.trim() !== "" &&
    isPhoneNumberValid &&
    (!isOwner || isAddressComplete(address));

  const handleSubmit = async () => {
    if (!user.id) return;

    const profile = {
      firstName: firstName.trim(),
      lastName: lastName.trim(),
      phoneNumber,
    };

    setIsSubmitting(true);
    try {
      const updatedUser = isOwner
        ? await updateOwnerAsync(user.id, { ...profile, address })
        : await updateTenantAsync(user.id, profile);

      setUserContext(updatedUser);
      await Promise.all([
        mutate(["users", user.email]),
        mutate(["owner", user.id]),
      ]);
      notify("Profil mis à jour.");
    } catch {
      notify("Votre profil n'a pas pu être mis à jour.", "error");
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <FormCard
      submitLabel="Enregistrer"
      isSubmitting={isSubmitting}
      isSubmitDisabled={!isValid}
      onSubmit={handleSubmit}
      onCancel={() => navigate("/dashboard")}
    >
      <FormSection title="Informations personnelles">
        <FormRow>
          <TextField
            label="Prénom"
            value={firstName}
            onChange={(e) => setFirstName(e.target.value)}
            required
          />
          <TextField
            label="Nom"
            value={lastName}
            onChange={(e) => setLastName(e.target.value)}
            required
          />
        </FormRow>
        <TextField
          label="Adresse mail"
          value={user.email ?? ""}
          helperText="Liée à votre compte de connexion, elle n'est pas modifiable ici."
          disabled
        />
        <TextField
          label="Téléphone"
          value={phoneNumber}
          onChange={(e) => setPhoneNumber(e.target.value)}
          error={!isPhoneNumberValid}
          helperText={
            isPhoneNumberValid
              ? "Format : +33612345678"
              : "Numéro de téléphone invalide"
          }
          required
        />
      </FormSection>

      {isOwner && (
        <FormSection
          title="Adresse légale"
          description="Elle figure sur les quittances de vos locataires."
        >
          <AddressFields address={address} onChange={setAddress} />
        </FormSection>
      )}
    </FormCard>
  );
}

export default ProfileForm;
