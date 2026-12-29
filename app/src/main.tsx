import { createRoot } from "react-dom/client";
import { RouterProvider } from "react-router-dom";
import { AppState, Auth0Provider } from "@auth0/auth0-react";
import { CssBaseline, ThemeProvider } from "@mui/material";
import "@fontsource/inter/400.css";
import "@fontsource/inter/500.css";
import "@fontsource/inter/600.css";
import "@fontsource/inter/700.css";
import router from "./router";
import theme from "./theme";
import "./style.css";
import { UserProvider } from "./contexts/UserContext";
import { NotificationProvider } from "./contexts/NotificationContext";
import AccessTokenProvider from "./auth/AccessTokenProvider";

// Return to the page that triggered the login (e.g. /invite?contractId=...)
const onRedirectCallback = (appState?: AppState) => {
  router.navigate(appState?.returnTo || "/", { replace: true });
};

createRoot(document.getElementById("root")!).render(
  <Auth0Provider
    domain={import.meta.env.VITE_AUTH0_DOMAIN}
    clientId={import.meta.env.VITE_AUTH0_CLIENT_ID}
    authorizationParams={{
      audience: import.meta.env.VITE_AUTH0_AUDIENCE,
      scope: "openid profile email",
      redirect_uri: window.location.origin,
    }}
    cacheLocation="localstorage"
    onRedirectCallback={onRedirectCallback}
  >
    <AccessTokenProvider>
      <ThemeProvider theme={theme}>
        <CssBaseline />
        <NotificationProvider>
          <UserProvider>
            <RouterProvider router={router} />
          </UserProvider>
        </NotificationProvider>
      </ThemeProvider>
    </AccessTokenProvider>
  </Auth0Provider>
);
