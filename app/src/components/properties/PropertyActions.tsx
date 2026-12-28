import DeleteOutlineIcon from "@mui/icons-material/DeleteOutline";
import EditOutlinedIcon from "@mui/icons-material/EditOutlined";
import { Box, IconButton, Tooltip } from "@mui/material";
import { AxiosError } from "axios";
import { useState } from "react";
import { Link } from "react-router-dom";
import { useNotification } from "../../contexts/NotificationContext";
import { useUserContext } from "../../contexts/UserContext";
import Property from "../../model/Property";
import { deletePropertyByIdAsync } from "../../services/properties/propertyServices";
import ConfirmDialog from "../ui/ConfirmDialog";

interface PropertyActionsProps {
  property: Property;
  onDeleted: () => void;
}

export default function PropertyActions({
  property,
  onDeleted,
}: PropertyActionsProps) {
  const [isDialogOpen, setIsDialogOpen] = useState(false);
  const { userContext } = useUserContext();
  const { notify } = useNotification();

  const handleDelete = async () => {
    if (!userContext?.id || !property.id) return;

    try {
      await deletePropertyByIdAsync(userContext.id, property.id);
      notify("Bien supprimé.");
      onDeleted();
    } catch (e) {
      const code = (e as AxiosError<{ code?: string }>).response?.data?.code;
      notify(
        code === "PropertyHasContracts"
          ? "Ce bien a des baux : il ne peut pas être supprimé, afin de conserver l'historique des loyers et des quittances."
          : "Le bien n'a pas pu être supprimé.",
        "error",
      );
    }
  };

  return (
    <Box sx={{ display: "flex", justifyContent: "flex-end", gap: 0.5 }}>
      <Tooltip title="Modifier">
        <IconButton
          size="small"
          component={Link}
          to={`/properties/${property.id}/edit`}
          aria-label="Modifier"
        >
          <EditOutlinedIcon fontSize="small" />
        </IconButton>
      </Tooltip>
      <Tooltip title="Supprimer">
        <IconButton
          size="small"
          onClick={() => setIsDialogOpen(true)}
          aria-label="Supprimer"
        >
          <DeleteOutlineIcon fontSize="small" />
        </IconButton>
      </Tooltip>

      <ConfirmDialog
        open={isDialogOpen}
        title="Supprimer ce bien ?"
        message={
          <>
            <strong>{property.name}</strong> sera définitivement supprimé. Cette
            action est irréversible.
          </>
        }
        confirmLabel="Supprimer"
        isDestructive
        onClose={() => setIsDialogOpen(false)}
        onConfirm={handleDelete}
      />
    </Box>
  );
}
