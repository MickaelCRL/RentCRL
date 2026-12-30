import { useAuth0 } from "@auth0/auth0-react";
import { useEffect } from "react";
import { useNavigate } from "react-router-dom";
import { useUserContext } from "../contexts/UserContext";
import useUser from "../services/users/useUser";
import AppShell from "./layout/AppShell";
import SpinnerLoading from "./ui/SpinnerLoading";
import ErrorState from "./ui/ErrorState";

// Guard for every authenticated page: requires an Auth0 session, a RentCRL
// profile and at least one role, then mounts the application frame once.
const Layout = () => {
  const { user, isLoading, isAuthenticated } = useAuth0();
  const { userContext, setUserContext, activeRole } = useUserContext();
  const navigate = useNavigate();
  const email = user?.email || "";
  const {
    user: userSwr,
    isLoading: isLoadingSwr,
    isError,
    isNotFound,
  } = useUser(email);

  useEffect(() => {
    if (isLoading) return;

    if (!isAuthenticated) {
      navigate("/");
      return;
    }

    if (userSwr && userSwr.id !== userContext?.id) {
      setUserContext(userSwr);
    } else if (isNotFound && !userContext?.id) {
      navigate("/registration");
    } else if (userContext?.id && !activeRole) {
      navigate("/welcome");
    }
  }, [isAuthenticated, isLoading, userSwr, isNotFound, userContext?.id, activeRole, navigate, setUserContext]);

  if (!userContext?.id || !activeRole) {
    if (isError && !isNotFound && !isLoadingSwr) {
      return <ErrorState message="Impossible de charger votre profil." />;
    }
    return <SpinnerLoading />;
  }

  return <AppShell />;
};

export default Layout;
