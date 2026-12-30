import {
  createContext,
  useCallback,
  useContext,
  useState,
  ReactNode,
  useEffect,
} from "react";
import { useSWRConfig } from "swr";
import User, { Role } from "../model/User";
import { AxiosError } from "axios";
import { useAuth0 } from "@auth0/auth0-react";
import { getCurrentUserAsync } from "../services/users/userServices";
import { getSavedRole, resolveActiveRole, saveRole } from "../utils/activeRole";

interface UserContextType {
  userContext?: User;
  setUserContext: (userContext: User) => void;
  // Space being used, undefined as long as the user has no role
  activeRole?: Role;
  setActiveRole: (role: Role) => void;
  isUserContextLoading: boolean;
}

const UserContext = createContext<UserContextType>({
  userContext: undefined,
  setUserContext: () => {},
  activeRole: undefined,
  setActiveRole: () => {},
  isUserContextLoading: true,
});

interface UserProviderProps {
  children: ReactNode;
}

export const UserProvider = ({ children }: UserProviderProps) => {
  const [userContext, setUser] = useState<User>();
  const [preferredRole, setPreferredRole] = useState(getSavedRole);
  const [isUserContextLoading, setIsUserContextLoading] = useState(true);

  const {
    user: auth0User,
    isAuthenticated,
    isLoading: isAuth0Loading,
  } = useAuth0();

  const { mutate } = useSWRConfig();
  const email = auth0User?.email;

  // The cached profile must follow, otherwise the guards would still see the old roles
  const setUserContext = useCallback(
    (user: User) => {
      setUser(user);
      if (email) mutate(["users", email], user, { revalidate: false });
    },
    [email, mutate],
  );

  const setActiveRole = useCallback((role: Role) => {
    saveRole(role);
    setPreferredRole(role);
  }, []);

  useEffect(() => {
    if (isAuth0Loading) return;

    const fetchDatabaseUser = async () => {
      if (isAuthenticated && auth0User?.email) {
        try {
          setIsUserContextLoading(true);
          const dbUser = await getCurrentUserAsync();

          if (dbUser) {
            setUser(dbUser);
          }
        } catch (error) {
          // A new user has no profile yet: the registration creates it
          if ((error as AxiosError).response?.status !== 404)
            console.error("Could not load the profile", error);
        } finally {
          setIsUserContextLoading(false);
        }
      } else {
        setIsUserContextLoading(false);
      }
    };

    fetchDatabaseUser();
  }, [isAuthenticated, isAuth0Loading, auth0User]);

  return (
    <UserContext.Provider
      value={{
        userContext,
        setUserContext,
        activeRole: resolveActiveRole(userContext?.roles, preferredRole),
        setActiveRole,
        isUserContextLoading,
      }}
    >
      {children}
    </UserContext.Provider>
  );
};

export const useUserContext = () => useContext(UserContext);
