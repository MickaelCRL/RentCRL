import { useAuth0 } from "@auth0/auth0-react";
import { useEffect } from "react";
import { useNavigate } from "react-router-dom";
import { useUserContext } from "../contexts/UserContext";
import useUser from "../services/users/useUser";
import AppShell from "./layout/AppShell";
import SpinnerLoading from "./ui/SpinnerLoading";
import ErrorState from "./ui/ErrorState";

// Guard for every authenticated page: requires an Auth0 session AND a RentCRL
// profile, then mounts the application frame once.
const Layout = () => {
  const { user, isLoading, isAuthenticated } = useAuth0();
  const { userContext, setUserContext } = useUserContext();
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
      navigate("/select-role");
    }
  }, [isAuthenticated, isLoading, userSwr, isNotFound, userContext?.id, navigate, setUserContext]);

  if (!userContext?.id) {
    if (isError && !isNotFound && !isLoadingSwr) {
      return <ErrorState message="Impossible de charger votre profil." />;
    }
    return <SpinnerLoading />;
  }

  return <AppShell />;
};

export default Layout;
