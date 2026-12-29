import { useAuth0 } from "@auth0/auth0-react";
import { ReactNode, useCallback, useRef } from "react";
import { setAccessTokenGetter } from "./accessToken";

// Auth0 errors meaning that only an interactive login can renew the session
const loginRequiredErrors = [
  "login_required",
  "consent_required",
  "interaction_required",
  "missing_refresh_token",
  "invalid_grant",
];

// Registered during render (not in an effect): children effects and SWR
// fetches run before a parent's effect, and they need the getter immediately.
function AccessTokenProvider({ children }: { children: ReactNode }) {
  const { getAccessTokenSilently, loginWithRedirect } = useAuth0();
  // Several requests can fail together: only the first one opens the login page
  const isRedirecting = useRef(false);

  const getAccessToken = useCallback(async () => {
    try {
      return await getAccessTokenSilently();
    } catch (error) {
      const code = (error as { error?: string }).error;
      if (code && loginRequiredErrors.includes(code)) {
        if (!isRedirecting.current) {
          isRedirecting.current = true;
          // The session has expired: log in again and come back to the same page
          await loginWithRedirect({
            appState: {
              returnTo: window.location.pathname + window.location.search,
            },
          });
        }
      } else {
        console.error("Could not get an access token", error);
      }
      throw error;
    }
  }, [getAccessTokenSilently, loginWithRedirect]);

  setAccessTokenGetter(getAccessToken);
  return <>{children}</>;
}

export default AccessTokenProvider;
