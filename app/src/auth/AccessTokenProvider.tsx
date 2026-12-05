import { useAuth0 } from "@auth0/auth0-react";
import { ReactNode } from "react";
import { setAccessTokenGetter } from "./accessToken";

// Registered during render (not in an effect): children effects and SWR
// fetches run before a parent's effect, and they need the getter immediately.
function AccessTokenProvider({ children }: { children: ReactNode }) {
  const { getAccessTokenSilently } = useAuth0();
  setAccessTokenGetter(getAccessTokenSilently);
  return <>{children}</>;
}

export default AccessTokenProvider;
