import { Skeleton } from "@mui/material";
import ProfileForm from "../components/profile/ProfileForm";
import ErrorState from "../components/ui/ErrorState";
import PageHeader from "../components/ui/PageHeader";
import { useUserContext } from "../contexts/UserContext";
import useOwner from "../services/users/useOwner";
import { layout } from "../theme";

function ProfilePage() {
  const { userContext } = useUserContext();
  const isOwner = userContext?.entityType === "Owner";
  const { owner, isError, mutate } = useOwner(
    isOwner ? userContext?.id : undefined,
  );

  const renderContent = () => {
    if (isError) return <ErrorState onRetry={() => mutate()} />;

    if (!userContext || (isOwner && !owner)) {
      return (
        <Skeleton
          variant="rounded"
          height={420}
          sx={{ maxWidth: layout.formMaxWidth }}
        />
      );
    }

    return (
      <ProfileForm
        key={userContext.id}
        user={userContext}
        initialAddress={owner?.address}
      />
    );
  };

  return (
    <>
      <PageHeader title="Mon profil" />
      {renderContent()}
    </>
  );
}

export default ProfilePage;
