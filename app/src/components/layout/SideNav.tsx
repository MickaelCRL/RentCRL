import DescriptionOutlinedIcon from "@mui/icons-material/DescriptionOutlined";
import HomeOutlinedIcon from "@mui/icons-material/HomeOutlined";
import HomeWorkOutlinedIcon from "@mui/icons-material/HomeWorkOutlined";
import AccountBalanceOutlinedIcon from "@mui/icons-material/AccountBalanceOutlined";
import ReceiptLongOutlinedIcon from "@mui/icons-material/ReceiptLongOutlined";
import {
  List,
  ListItemButton,
  ListItemIcon,
  ListItemText,
  Tooltip,
} from "@mui/material";
import { ReactElement } from "react";
import { Link, useLocation } from "react-router-dom";
import { useUserContext } from "../../contexts/UserContext";
import User from "../../model/User";

interface NavItem {
  label: string;
  path: string;
  icon: ReactElement;
}

const navItemsByRole: Record<NonNullable<User["entityType"]>, NavItem[]> = {
  Owner: [
    { label: "Accueil", path: "/dashboard", icon: <HomeOutlinedIcon /> },
    { label: "Biens", path: "/properties", icon: <HomeWorkOutlinedIcon /> },
    { label: "Baux", path: "/contracts", icon: <DescriptionOutlinedIcon /> },
    { label: "Loyers", path: "/rents", icon: <ReceiptLongOutlinedIcon /> },
    {
      label: "Encaissement",
      path: "/payment-account",
      icon: <AccountBalanceOutlinedIcon />,
    },
  ],
  Tenant: [
    { label: "Mon logement", path: "/dashboard", icon: <HomeOutlinedIcon /> },
  ],
};

interface SideNavProps {
  isCollapsed: boolean;
  onNavigate?: () => void;
}

function SideNav({ isCollapsed, onNavigate }: SideNavProps) {
  const { userContext } = useUserContext();
  const { pathname } = useLocation();

  const items = userContext?.entityType
    ? navItemsByRole[userContext.entityType]
    : [];

  const isActive = (path: string) =>
    pathname === path || pathname.startsWith(`${path}/`);

  return (
    <List component="nav" sx={{ px: 1, py: 1.5 }} aria-label="Navigation">
      {items.map((item) => (
        <Tooltip
          key={item.path}
          title={isCollapsed ? item.label : ""}
          placement="right"
        >
          <ListItemButton
            component={Link}
            to={item.path}
            selected={isActive(item.path)}
            onClick={onNavigate}
            sx={{
              mb: 0.5,
              px: 1.25,
              justifyContent: isCollapsed ? "center" : "flex-start",
            }}
          >
            <ListItemIcon sx={{ minWidth: isCollapsed ? 0 : 36 }}>
              {item.icon}
            </ListItemIcon>
            {!isCollapsed && (
              <ListItemText
                primary={item.label}
                slotProps={{ primary: { variant: "body1", fontWeight: 500 } }}
              />
            )}
          </ListItemButton>
        </Tooltip>
      ))}
    </List>
  );
}

export default SideNav;
