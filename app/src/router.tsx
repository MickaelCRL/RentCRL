import { createBrowserRouter } from "react-router";
import App from "./App";
import Layout from "./components/Layout";
import RequireRole from "./components/layout/RequireRole";
import Registration from "./pages/registration";
import Properties from "./pages/properties";
import NewPropertyPage from "./pages/properties/new";
import Contracts from "./pages/contracts";
import NewContractPage from "./pages/contracts/new";
import SelectRolePage from "./pages/select-role";
import Dashboard from "./pages/dashboard";
import EditPropertyPage from "./pages/properties/edit";
import InvitePage from "./pages/invite";
import Rents from "./pages/rents";

const router = createBrowserRouter([
  {
    path: "/",
    element: <App />,
  },
  {
    path: "/select-role",
    element: <SelectRolePage />,
  },
  {
    path: "/registration",
    element: <Registration />,
  },
  {
    path: "/invite",
    element: <InvitePage />,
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
            path: "/rents",
            element: <Rents />,
          },
        ],
      },
    ],
  },
]);

export default router;
