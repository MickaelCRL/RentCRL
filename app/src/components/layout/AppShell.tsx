import { Box, Drawer, useMediaQuery, useTheme } from "@mui/material";
import { useState } from "react";
import { Outlet } from "react-router-dom";
import { layout } from "../../theme";
import SideNav from "./SideNav";
import TopBar from "./TopBar";

const COLLAPSED_STORAGE_KEY = "rentcrl.sideNavCollapsed";

function readCollapsedPreference() {
  try {
    return localStorage.getItem(COLLAPSED_STORAGE_KEY) === "true";
  } catch {
    return false;
  }
}

// Authenticated application frame, mounted once by Layout: pages only render
// their content through <Outlet />.
function AppShell() {
  const theme = useTheme();
  const isDesktop = useMediaQuery(theme.breakpoints.up("md"));
  const [isCollapsed, setIsCollapsed] = useState(readCollapsedPreference);
  const [isMobileOpen, setIsMobileOpen] = useState(false);

  const handleMenuClick = () => {
    if (!isDesktop) {
      setIsMobileOpen(true);
      return;
    }

    setIsCollapsed((previous) => {
      try {
        localStorage.setItem(COLLAPSED_STORAGE_KEY, String(!previous));
      } catch {
        // Preference is a convenience only
      }
      return !previous;
    });
  };

  const desktopWidth = isCollapsed
    ? layout.sideNavCollapsedWidth
    : layout.sideNavWidth;

  return (
    <Box sx={{ display: "flex", minHeight: "100vh" }}>
      <TopBar onMenuClick={handleMenuClick} />

      {isDesktop ? (
        <Drawer
          variant="permanent"
          sx={{
            width: desktopWidth,
            flexShrink: 0,
            transition: theme.transitions.create("width"),
            "& .MuiDrawer-paper": {
              width: desktopWidth,
              top: layout.topBarHeight,
              height: `calc(100% - ${layout.topBarHeight}px)`,
              overflowX: "hidden",
              transition: theme.transitions.create("width"),
            },
          }}
        >
          <SideNav isCollapsed={isCollapsed} />
        </Drawer>
      ) : (
        <Drawer
          variant="temporary"
          open={isMobileOpen}
          onClose={() => setIsMobileOpen(false)}
          ModalProps={{ keepMounted: true }}
          sx={{ "& .MuiDrawer-paper": { width: layout.sideNavWidth } }}
        >
          <Box sx={{ height: layout.topBarHeight }} />
          <SideNav
            isCollapsed={false}
            onNavigate={() => setIsMobileOpen(false)}
          />
        </Drawer>
      )}

      <Box
        component="main"
        sx={{ flexGrow: 1, minWidth: 0, pt: `${layout.topBarHeight}px` }}
      >
        <Box
          sx={{
            maxWidth: 1280,
            mx: "auto",
            px: { xs: 2, md: 4 },
            py: { xs: 2, md: 3 },
          }}
        >
          <Outlet />
        </Box>
      </Box>
    </Box>
  );
}

export default AppShell;
