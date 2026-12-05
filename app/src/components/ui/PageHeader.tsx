import { Box, Breadcrumbs, Link as MuiLink, Typography } from "@mui/material";
import { ReactNode } from "react";
import { Link } from "react-router-dom";
import BreadcrumbItem from "../../model/BreadcrumbItem";

interface PageHeaderProps {
  title: string;
  description?: ReactNode;
  breadcrumbs?: BreadcrumbItem[];
  actions?: ReactNode;
}

// Title + optional breadcrumbs on the left, command bar on the right.
function PageHeader({
  title,
  description,
  breadcrumbs,
  actions,
}: PageHeaderProps) {
  return (
    <Box sx={{ mb: 3 }}>
      {breadcrumbs && breadcrumbs.length > 0 && (
        <Breadcrumbs sx={{ mb: 1, fontSize: 13 }}>
          {breadcrumbs.map((breadcrumb) =>
            breadcrumb.href ? (
              <MuiLink
                key={breadcrumb.label}
                component={Link}
                to={breadcrumb.href}
                underline="hover"
                color="text.secondary"
              >
                {breadcrumb.label}
              </MuiLink>
            ) : (
              <Typography
                key={breadcrumb.label}
                variant="body2"
                color="text.primary"
              >
                {breadcrumb.label}
              </Typography>
            ),
          )}
        </Breadcrumbs>
      )}
      <Box
        sx={{
          display: "flex",
          alignItems: { xs: "flex-start", sm: "center" },
          justifyContent: "space-between",
          flexDirection: { xs: "column", sm: "row" },
          gap: 2,
        }}
      >
        <Box>
          <Typography variant="h5" component="h1">
            {title}
          </Typography>
          {description && (
            <Typography variant="body2" color="text.secondary" sx={{ mt: 0.5 }}>
              {description}
            </Typography>
          )}
        </Box>
        {actions && <Box sx={{ display: "flex", gap: 1 }}>{actions}</Box>}
      </Box>
    </Box>
  );
}

export default PageHeader;
