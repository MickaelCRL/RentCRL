import { Box, Paper, Skeleton, Typography } from "@mui/material";
import { ReactNode } from "react";

interface StatCardProps {
  label: string;
  value: ReactNode;
  icon: ReactNode;
  isLoading?: boolean;
}

function StatCard({ label, value, icon, isLoading = false }: StatCardProps) {
  return (
    <Paper sx={{ p: 2.5, display: "flex", alignItems: "center", gap: 2 }}>
      <Box
        sx={{
          width: 40,
          height: 40,
          borderRadius: 1,
          display: "grid",
          placeItems: "center",
          bgcolor: "primary.light",
          color: "primary.main",
          flexShrink: 0,
        }}
      >
        {icon}
      </Box>
      <Box sx={{ minWidth: 0 }}>
        <Typography variant="body2" color="text.secondary" noWrap>
          {label}
        </Typography>
        <Typography variant="h5" component="div">
          {isLoading ? <Skeleton width={60} /> : value}
        </Typography>
      </Box>
    </Paper>
  );
}

export default StatCard;
