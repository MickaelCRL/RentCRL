import { Box, Typography } from "@mui/material";
import { ReactNode } from "react";

interface InfoRowProps {
  label: string;
  value: ReactNode;
}

function InfoRow({ label, value }: InfoRowProps) {
  return (
    <Box sx={{ display: "flex", justifyContent: "space-between", gap: 2 }}>
      <Typography variant="body2" color="text.secondary">
        {label}
      </Typography>
      <Typography variant="body2" component="div" sx={{ textAlign: "right" }}>
        {value}
      </Typography>
    </Box>
  );
}

export default InfoRow;
