import { alpha, createTheme } from "@mui/material/styles";

// Fluent-inspired back-office theme: neutral surfaces, 1px borders instead of
// shadows, dense tables. Color is reserved for primary actions and status.
// Components must read colors from the theme (e.g. "text.secondary",
// "divider"), never hard-code them.

const palette = {
  primary: { main: "#283593", dark: "#1A237E", light: "#E8EAF6" },
  background: { default: "#FAF9F8", paper: "#FFFFFF" },
  divider: "#EDEBE9",
  text: { primary: "#201F1E", secondary: "#605E5C", disabled: "#A19F9D" },
  success: { main: "#107C10", light: "#DFF6DD" },
  warning: { main: "#8A6100", light: "#FFF4CE" },
  error: { main: "#D13438", light: "#FDE7E9" },
  info: { main: "#0078D4", light: "#EFF6FC" },
};

export const layout = {
  topBarHeight: 48,
  sideNavWidth: 240,
  sideNavCollapsedWidth: 56,
  formMaxWidth: 720,
};

const theme = createTheme({
  palette,
  shape: { borderRadius: 4 },
  typography: {
    fontFamily: "Inter, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif",
    fontSize: 14,
    h4: { fontSize: 28, fontWeight: 600, letterSpacing: -0.5 },
    h5: { fontSize: 20, fontWeight: 600 },
    h6: { fontSize: 16, fontWeight: 600 },
    subtitle1: { fontSize: 14, fontWeight: 600 },
    subtitle2: { fontSize: 13, fontWeight: 600 },
    body1: { fontSize: 14 },
    body2: { fontSize: 13 },
    caption: { fontSize: 12 },
    overline: { fontSize: 11, fontWeight: 600, letterSpacing: 0.6 },
    button: { textTransform: "none", fontWeight: 600 },
  },
  components: {
    MuiCssBaseline: {
      styleOverrides: {
        body: {
          backgroundColor: palette.background.default,
          fontVariantNumeric: "tabular-nums",
        },
      },
    },
    MuiButton: {
      defaultProps: { disableElevation: true },
      styleOverrides: { root: { borderRadius: 4, paddingInline: 16 } },
    },
    MuiIconButton: {
      styleOverrides: { root: { borderRadius: 4 } },
    },
    MuiPaper: {
      // Flat surfaces get a border; floating ones (menus, dialogs) keep their shadow
      defaultProps: { elevation: 0 },
      styleOverrides: {
        root: ({ ownerState }) =>
          ownerState.variant !== "outlined" && ownerState.elevation === 0
            ? { border: `1px solid ${palette.divider}` }
            : {},
      },
    },
    MuiAppBar: {
      defaultProps: { elevation: 0, color: "inherit" },
      styleOverrides: {
        root: {
          border: "none",
          borderBottom: `1px solid ${palette.divider}`,
          backgroundColor: palette.background.paper,
        },
      },
    },
    MuiDrawer: {
      styleOverrides: {
        paper: {
          border: "none",
          borderRight: `1px solid ${palette.divider}`,
          backgroundColor: palette.background.paper,
        },
      },
    },
    MuiTextField: {
      defaultProps: { size: "small", fullWidth: true },
    },
    MuiTableCell: {
      styleOverrides: {
        head: {
          fontSize: 12,
          fontWeight: 600,
          color: palette.text.secondary,
          backgroundColor: palette.background.paper,
          borderBottom: `1px solid ${palette.divider}`,
          paddingTop: 10,
          paddingBottom: 10,
        },
        body: {
          fontSize: 13,
          borderBottom: `1px solid ${palette.divider}`,
          paddingTop: 10,
          paddingBottom: 10,
        },
      },
    },
    MuiTableRow: {
      styleOverrides: {
        root: {
          "&:last-child td": { borderBottom: 0 },
          "&.MuiTableRow-hover:hover": {
            backgroundColor: palette.background.default,
          },
        },
      },
    },
    MuiChip: {
      styleOverrides: {
        root: { borderRadius: 4, fontWeight: 600, fontSize: 12 },
        sizeSmall: { height: 22 },
      },
    },
    MuiListItemButton: {
      styleOverrides: {
        root: {
          borderRadius: 4,
          minHeight: 40,
          "&.Mui-selected": {
            backgroundColor: alpha(palette.primary.main, 0.08),
            color: palette.primary.main,
            boxShadow: `inset 3px 0 0 ${palette.primary.main}`,
            "& .MuiListItemIcon-root": { color: palette.primary.main },
          },
          "&.Mui-selected:hover": {
            backgroundColor: alpha(palette.primary.main, 0.12),
          },
        },
      },
    },
    MuiListItemIcon: {
      styleOverrides: { root: { minWidth: 36, color: palette.text.secondary } },
    },
    MuiTooltip: {
      defaultProps: { arrow: true },
    },
    MuiDialog: {
      styleOverrides: { paper: { borderRadius: 8 } },
    },
    MuiAlert: {
      styleOverrides: { root: { borderRadius: 4 } },
    },
  },
});

export default theme;
