import {
  Box,
  Paper,
  Skeleton,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Typography,
  useMediaQuery,
  useTheme,
} from "@mui/material";
import { ReactNode } from "react";

export interface DataTableColumn<T> {
  id: string;
  header: string;
  render: (row: T) => ReactNode;
  align?: "left" | "right" | "center";
  width?: number | string;
  // Shown as the card title on mobile
  isPrimary?: boolean;
}

interface DataTableProps<T> {
  columns: DataTableColumn<T>[];
  rows: T[];
  getRowId: (row: T) => string;
  renderActions?: (row: T) => ReactNode;
  isLoading?: boolean;
}

const SKELETON_ROWS = 4;

// Actions stay reachable when the table is wider than the window
const stickyActionsSx = {
  position: "sticky",
  right: 0,
  bgcolor: "background.paper",
} as const;

// Dense flat table on desktop, stacked cards below "md" (tenants and owners
// on phones). Columns are declared once and used by both renderings.
function DataTable<T>({
  columns,
  rows,
  getRowId,
  renderActions,
  isLoading = false,
}: DataTableProps<T>) {
  const theme = useTheme();
  const isMobile = useMediaQuery(theme.breakpoints.down("md"));

  if (isMobile) {
    const primaryColumn = columns.find((c) => c.isPrimary) ?? columns[0];
    const otherColumns = columns.filter((c) => c !== primaryColumn);

    if (isLoading) {
      return (
        <Stack spacing={1.5}>
          {Array.from({ length: SKELETON_ROWS }).map((_, index) => (
            <Skeleton key={index} variant="rounded" height={96} />
          ))}
        </Stack>
      );
    }

    return (
      <Stack spacing={1.5}>
        {rows.map((row) => (
          <Paper key={getRowId(row)} sx={{ p: 2 }}>
            <Box
              sx={{
                display: "flex",
                alignItems: "flex-start",
                justifyContent: "space-between",
                gap: 1,
                mb: 1.5,
              }}
            >
              <Typography variant="subtitle1" component="div">
                {primaryColumn.render(row)}
              </Typography>
              {renderActions?.(row)}
            </Box>
            <Box
              sx={{
                display: "grid",
                gridTemplateColumns: "repeat(2, minmax(0, 1fr))",
                gap: 1.5,
              }}
            >
              {otherColumns.map((column) => (
                <Box key={column.id} sx={{ minWidth: 0 }}>
                  <Typography
                    variant="caption"
                    color="text.secondary"
                    component="div"
                  >
                    {column.header}
                  </Typography>
                  <Typography variant="body2" component="div" noWrap>
                    {column.render(row)}
                  </Typography>
                </Box>
              ))}
            </Box>
          </Paper>
        ))}
      </Stack>
    );
  }

  return (
    <TableContainer component={Paper}>
      <Table size="small">
        <TableHead>
          <TableRow>
            {columns.map((column) => (
              <TableCell
                key={column.id}
                align={column.align}
                sx={{ width: column.width }}
              >
                {column.header}
              </TableCell>
            ))}
            {renderActions && (
              <TableCell
                align="right"
                sx={{ width: 120, ...stickyActionsSx }}
              />
            )}
          </TableRow>
        </TableHead>
        <TableBody>
          {isLoading
            ? Array.from({ length: SKELETON_ROWS }).map((_, index) => (
                <TableRow key={index}>
                  {columns.map((column) => (
                    <TableCell key={column.id}>
                      <Skeleton />
                    </TableCell>
                  ))}
                  {renderActions && <TableCell />}
                </TableRow>
              ))
            : rows.map((row) => (
                <TableRow key={getRowId(row)} hover>
                  {columns.map((column) => (
                    <TableCell key={column.id} align={column.align}>
                      {column.render(row)}
                    </TableCell>
                  ))}
                  {renderActions && (
                    <TableCell align="right" sx={stickyActionsSx}>
                      {renderActions(row)}
                    </TableCell>
                  )}
                </TableRow>
              ))}
        </TableBody>
      </Table>
    </TableContainer>
  );
}

export default DataTable;
