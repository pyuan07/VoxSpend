/**
 * Application paths for consistent routing
 */
export const paths = {
  // Auth paths
  LOGIN: "/login",
  REGISTER: "/register",
  FORGOT_PASSWORD: "/forgot-password",
  RESET_PASSWORD: "/reset-password",

  // Main application paths
  DASHBOARD: "/dashboard",
  PROFILE: "/profile",
  ANALYTICS: "/analytics",

  // Transaction paths
  TransactionS: "/Transactions",
  ADD_Transaction: "/Transactions/new",
  EDIT_Transaction: (id: string | number) => `/Transactions/${id}`,
};

export default paths;
