import { Box, Paper, Typography } from "@mui/material";
import { ReactNode } from "react";
import { Link } from "react-router-dom";
import logoInline from "../../static/img/logo-inline.png";
import UserMenu from "./UserMenu";

interface AuthLayoutProps {
  title?: string;
  subtitle?: ReactNode;
  maxWidth?: number;
  children: ReactNode;
}

// Frame for public / onboarding pages (select role, registration, invitation):
// centered card, no application navigation.
function AuthLayout({
  title,
  subtitle,
  maxWidth = 480,
  children,
}: AuthLayoutProps) {
  return (
    <Box
      sx={{
        minHeight: "100vh",
        display: "flex",
        flexDirection: "column",
        bgcolor: "background.default",
      }}
    >
      <Box
        component="header"
        sx={{
          height: 56,
          px: { xs: 2, md: 3 },
          display: "flex",
          alignItems: "center",
          justifyContent: "space-between",
        }}
      >
        <Box component={Link} to="/" sx={{ display: "flex" }}>
          <img src={logoInline} alt="RentCRL" style={{ height: 26 }} />
        </Box>
        <UserMenu />
      </Box>

      <Box
        component="main"
        sx={{
          flexGrow: 1,
          display: "flex",
          alignItems: { xs: "flex-start", sm: "center" },
          justifyContent: "center",
          px: 2,
          py: { xs: 3, sm: 6 },
        }}
      >
        <Paper sx={{ width: "100%", maxWidth, p: { xs: 3, sm: 4 } }}>
          {title && (
            <Typography variant="h5" component="h1" gutterBottom>
              {title}
            </Typography>
          )}
          {subtitle && (
            <Typography variant="body1" color="text.secondary" sx={{ mb: 3 }}>
              {subtitle}
            </Typography>
          )}
          {children}
        </Paper>
      </Box>
    </Box>
  );
}

export default AuthLayout;
