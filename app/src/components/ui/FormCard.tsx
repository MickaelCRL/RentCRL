import {
  Box,
  Button,
  CircularProgress,
  Paper,
  Typography,
} from "@mui/material";
import { FormEvent, ReactNode } from "react";
import { layout } from "../../theme";

interface FormCardProps {
  children: ReactNode;
  submitLabel: string;
  isSubmitting?: boolean;
  isSubmitDisabled?: boolean;
  onSubmit: () => void;
  onCancel?: () => void;
}

// Standard form container: max readable width, actions aligned bottom-right.
export function FormCard({
  children,
  submitLabel,
  isSubmitting = false,
  isSubmitDisabled = false,
  onSubmit,
  onCancel,
}: FormCardProps) {
  const handleSubmit = (e: FormEvent) => {
    e.preventDefault();
    onSubmit();
  };

  return (
    <Paper
      component="form"
      onSubmit={handleSubmit}
      sx={{ maxWidth: layout.formMaxWidth, p: { xs: 2, sm: 3 } }}
    >
      <Box sx={{ display: "flex", flexDirection: "column", gap: 3 }}>
        {children}
      </Box>
      <Box
        sx={{
          display: "flex",
          justifyContent: "flex-end",
          gap: 1,
          mt: 4,
          pt: 2,
          borderTop: 1,
          borderColor: "divider",
        }}
      >
        {onCancel && (
          <Button onClick={onCancel} color="inherit" disabled={isSubmitting}>
            Annuler
          </Button>
        )}
        <Button
          type="submit"
          variant="contained"
          disabled={isSubmitting || isSubmitDisabled}
          sx={{ minWidth: 140 }}
        >
          {isSubmitting ? (
            <CircularProgress size={20} color="inherit" />
          ) : (
            submitLabel
          )}
        </Button>
      </Box>
    </Paper>
  );
}

interface FormSectionProps {
  title: string;
  description?: string;
  children: ReactNode;
}

export function FormSection({
  title,
  description,
  children,
}: FormSectionProps) {
  return (
    <Box component="section">
      <Typography variant="subtitle1">{title}</Typography>
      {description && (
        <Typography variant="body2" color="text.secondary">
          {description}
        </Typography>
      )}
      <Box sx={{ display: "flex", flexDirection: "column", gap: 2, mt: 1.5 }}>
        {children}
      </Box>
    </Box>
  );
}

// Responsive row of fields: stacked on phones, side by side from "sm".
export function FormRow({ children }: { children: ReactNode }) {
  return (
    <Box
      sx={{
        display: "flex",
        flexDirection: { xs: "column", sm: "row" },
        gap: 2,
        "& > *": { flex: 1 },
      }}
    >
      {children}
    </Box>
  );
}
