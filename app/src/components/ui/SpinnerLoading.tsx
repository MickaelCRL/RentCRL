import { Box, CircularProgress } from "@mui/material";

// Full-screen loader for auth / profile resolution.
function SpinnerLoading() {
  return (
    <Box
      sx={{
        minHeight: "100vh",
        display: "flex",
        alignItems: "center",
        justifyContent: "center",
      }}
    >
      <CircularProgress />
    </Box>
  );
}

export default SpinnerLoading;
