import ContentCopyOutlinedIcon from "@mui/icons-material/ContentCopyOutlined";
import { Box, IconButton, Tooltip, Typography } from "@mui/material";
import { useNotification } from "../../contexts/NotificationContext";

// Groups of 4 characters, as printed on French bank details
function formatIban(iban: string) {
  return iban.replace(/(.{4})(?=.)/g, "$1 ");
}

function IbanValue({ iban }: { iban: string }) {
  const { notify } = useNotification();

  const handleCopy = async () => {
    try {
      await navigator.clipboard.writeText(iban);
      notify("IBAN copié.");
    } catch {
      notify("L'IBAN n'a pas pu être copié.", "error");
    }
  };

  return (
    <Box sx={{ display: "flex", alignItems: "center", gap: 0.5 }}>
      <Typography
        variant="body2"
        component="span"
        sx={{ fontVariantNumeric: "tabular-nums", whiteSpace: "normal" }}
      >
        {formatIban(iban)}
      </Typography>
      <Tooltip title="Copier l'IBAN">
        <IconButton
          size="small"
          onClick={handleCopy}
          aria-label="Copier l'IBAN"
        >
          <ContentCopyOutlinedIcon fontSize="small" />
        </IconButton>
      </Tooltip>
    </Box>
  );
}

export default IbanValue;
