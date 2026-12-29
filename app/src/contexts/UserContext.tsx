import {
  createContext,
  useContext,
  useState,
  ReactNode,
  useEffect,
} from "react";
import User from "../model/User";
import { AxiosError } from "axios";
import { useAuth0 } from "@auth0/auth0-react";
import { getCurrentUserAsync } from "../services/users/userServices";

interface UserContextType {
  userContext?: User;
  setUserContext: (userContext: User) => void;
  isUserContextLoading: boolean;
}

const UserContext = createContext<UserContextType>({
  userContext: undefined,
  setUserContext: () => {},
  isUserContextLoading: true,
});

interface UserProviderProps {
  children: ReactNode;
}

export const UserProvider = ({ children }: UserProviderProps) => {
  const [userContext, setUserContext] = useState<User>();
  const [isUserContextLoading, setIsUserContextLoading] = useState(true);

  const {
    user: auth0User,
    isAuthenticated,
    isLoading: isAuth0Loading,
  } = useAuth0();

  useEffect(() => {
    if (isAuth0Loading) return;

    const fetchDatabaseUser = async () => {
      if (isAuthenticated && auth0User?.email) {
        try {
          setIsUserContextLoading(true);
          const dbUser = await getCurrentUserAsync();

          if (dbUser) {
            setUserContext(dbUser);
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
        isUserContextLoading,
      }}
    >
      {children}
    </UserContext.Provider>
  );
};

export const useUserContext = () => useContext(UserContext);
