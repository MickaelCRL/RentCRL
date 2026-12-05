import MenuIcon from "@mui/icons-material/Menu";
import { AppBar, Box, IconButton, Toolbar, Tooltip } from "@mui/material";
import { Link } from "react-router-dom";
import { layout } from "../../theme";
import logoInline from "../../static/img/logo-inline.png";
import UserMenu from "./UserMenu";

interface TopBarProps {
  onMenuClick?: () => void;
}

function TopBar({ onMenuClick }: TopBarProps) {
  return (
    <AppBar
      position="fixed"
      sx={{ zIndex: (theme) => theme.zIndex.drawer + 1 }}
    >
      <Toolbar
        disableGutters
        sx={{
          minHeight: `${layout.topBarHeight}px !important`,
          px: 1,
          gap: 1,
        }}
      >
        {onMenuClick && (
          <Tooltip title="Menu">
            <IconButton onClick={onMenuClick} aria-label="Menu" size="small">
              <MenuIcon fontSize="small" />
            </IconButton>
          </Tooltip>
        )}
        <Box
          component={Link}
          to="/dashboard"
          sx={{ display: "flex", alignItems: "center", ml: 0.5 }}
        >
          <img src={logoInline} alt="RentCRL" style={{ height: 26 }} />
        </Box>
        <Box sx={{ flexGrow: 1 }} />
        <UserMenu />
      </Toolbar>
    </AppBar>
  );
}

export default TopBar;
