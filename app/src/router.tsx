import { createBrowserRouter } from "react-router-dom";
import App from "./App";
import Layout from "./components/Layout";
import RequireRole from "./components/layout/RequireRole";
import Registration from "./pages/registration";
import Properties from "./pages/properties";
import NewPropertyPage from "./pages/properties/new";
import Contracts from "./pages/contracts";
import NewContractPage from "./pages/contracts/new";
import WelcomePage from "./pages/welcome";
import BecomeOwnerPage from "./pages/become-owner";
import Dashboard from "./pages/dashboard";
import EditPropertyPage from "./pages/properties/edit";
import EditContractPage from "./pages/contracts/edit";
import PropertyDetailPage from "./pages/properties/detail";
import ProfilePage from "./pages/profile";
import InvitePage from "./pages/invite";
import TermsPage from "./pages/terms";
import Rents from "./pages/rents";
import PaymentAccountPage from "./pages/payment-account";

const router = createBrowserRouter([
  {
    path: "/",
    element: <App />,
  },
  {
    path: "/registration",
    element: <Registration />,
  },
  {
    path: "/welcome",
    element: <WelcomePage />,
  },
  {
    path: "/become-owner",
    element: <BecomeOwnerPage />,
  },
  {
    path: "/invite",
    element: <InvitePage />,
  },
  {
    path: "/terms",
    element: <TermsPage />,
  },
  {
    // Authenticated pages: Layout checks the session/profile and mounts the AppShell once
    element: <Layout />,
    children: [
      {
        path: "/dashboard",
        element: <Dashboard />,
      },
      {
        path: "/profile",
        element: <ProfilePage />,
      },
      {
        element: <RequireRole role="Owner" />,
        children: [
          {
            path: "/properties",
            element: <Properties />,
          },
          {
            path: "/properties/new",
            element: <NewPropertyPage />,
          },
          {
            path: "/properties/:id",
            element: <PropertyDetailPage />,
          },
          {
            path: "/properties/:id/edit",
            element: <EditPropertyPage />,
          },
          {
            path: "/contracts",
            element: <Contracts />,
          },
          {
            path: "/contracts/new",
            element: <NewContractPage />,
          },
          {
            path: "/contracts/:id/edit",
            element: <EditContractPage />,
          },
          {
            path: "/rents",
            element: <Rents />,
          },
          {
            path: "/payment-account",
            element: <PaymentAccountPage />,
          },
        ],
      },
    ],
  },
]);

export default router;
