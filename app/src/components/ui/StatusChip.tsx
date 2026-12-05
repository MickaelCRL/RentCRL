import { Chip } from "@mui/material";

export type StatusTone = "success" | "warning" | "error" | "info" | "neutral";

interface StatusChipProps {
  label: string;
  tone?: StatusTone;
}

// Soft background + strong text, readable in tables without shouting.
function StatusChip({ label, tone = "neutral" }: StatusChipProps) {
  return (
    <Chip
      label={label}
      size="small"
      sx={
        tone === "neutral"
          ? { bgcolor: "background.default", color: "text.secondary" }
          : { bgcolor: `${tone}.light`, color: `${tone}.main` }
      }
    />
  );
}

export default StatusChip;
