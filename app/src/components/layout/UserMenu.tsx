import { useAuth0 } from "@auth0/auth0-react";
import HomeWorkOutlinedIcon from "@mui/icons-material/HomeWorkOutlined";
import LogoutIcon from "@mui/icons-material/Logout";
import PersonOutlineIcon from "@mui/icons-material/PersonOutline";
import SwapHorizIcon from "@mui/icons-material/SwapHoriz";
import {
  Avatar,
  Box,
  Divider,
  IconButton,
  ListItemIcon,
  Menu,
  MenuItem,
  Tooltip,
  Typography,
} from "@mui/material";
import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { useUserContext } from "../../contexts/UserContext";
import { Role } from "../../model/User";

const roleLabels: Record<Role, string> = {
  Owner: "Propriétaire",
  Tenant: "Locataire",
};

function UserMenu() {
  const { user, logout } = useAuth0();
  const { userContext, activeRole, setActiveRole } = useUserContext();
  const navigate = useNavigate();
  const [anchorEl, setAnchorEl] = useState<HTMLElement | null>(null);

  if (!user) return null;

  const displayName =
    userContext?.firstName && userContext?.lastName
      ? `${userContext.firstName} ${userContext.lastName}`
      : user.name;
  const initials = (displayName || user.email || "?")
    .split(" ")
    .map((part) => part[0])
    .join("")
    .slice(0, 2)
    .toUpperCase();

  const roles = userContext?.roles ?? [];
  const otherRole = roles.find((role) => role !== activeRole);

  const handleSwitch = (role: Role) => {
    setAnchorEl(null);
    setActiveRole(role);
    navigate("/dashboard");
  };

  const handleLogout = () => {
    logout({ logoutParams: { returnTo: window.location.origin } });
  };

  return (
    <>
      <Tooltip title="Mon compte">
        <IconButton
          onClick={(e) => setAnchorEl(e.currentTarget)}
          size="small"
          aria-label="Mon compte"
        >
          <Avatar
            src={user.picture}
            alt={displayName}
            sx={{
              width: 32,
              height: 32,
              fontSize: 13,
              bgcolor: "primary.main",
            }}
          >
            {initials}
          </Avatar>
        </IconButton>
      </Tooltip>
      <Menu
        anchorEl={anchorEl}
        open={!!anchorEl}
        onClose={() => setAnchorEl(null)}
        anchorOrigin={{ vertical: "bottom", horizontal: "right" }}
        transformOrigin={{ vertical: "top", horizontal: "right" }}
        slotProps={{ paper: { sx: { minWidth: 240, mt: 0.5 } } }}
      >
        <Box sx={{ px: 2, py: 1.5 }}>
          <Typography variant="subtitle1" noWrap>
            {displayName}
          </Typography>
          <Typography variant="body2" color="text.secondary" noWrap>
            {user.email}
          </Typography>
          {activeRole && (
            <Typography variant="caption" color="text.secondary">
              {roleLabels[activeRole]}
            </Typography>
          )}
        </Box>
        <Divider />
        {otherRole && (
          <MenuItem onClick={() => handleSwitch(otherRole)}>
            <ListItemIcon>
              <SwapHorizIcon fontSize="small" />
            </ListItemIcon>
            Espace {roleLabels[otherRole].toLowerCase()}
          </MenuItem>
        )}
        {roles.length > 0 && !roles.includes("Owner") && (
          <MenuItem
            component={Link}
            to="/become-owner"
            onClick={() => setAnchorEl(null)}
          >
            <ListItemIcon>
              <HomeWorkOutlinedIcon fontSize="small" />
            </ListItemIcon>
            Louer mon bien
          </MenuItem>
        )}
        {activeRole && (
          <MenuItem
            component={Link}
            to="/profile"
            onClick={() => setAnchorEl(null)}
          >
            <ListItemIcon>
              <PersonOutlineIcon fontSize="small" />
            </ListItemIcon>
            Mon profil
          </MenuItem>
        )}
        <MenuItem onClick={handleLogout}>
          <ListItemIcon>
            <LogoutIcon fontSize="small" />
          </ListItemIcon>
          Se déconnecter
        </MenuItem>
      </Menu>
    </>
  );
}

export default UserMenu;
