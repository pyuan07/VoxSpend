import { useEffect } from "react";
import {
  BrowserRouter as Router,
  Routes,
  Route,
  Navigate,
} from "react-router-dom";
import LoginPage from "./pages/Auth/LoginPage";
import RegisterPage from "./pages/Auth/RegisterPage";
import ForgotPasswordPage from "./pages/Auth/ForgotPasswordPage";
import ResetPasswordPage from "./pages/Auth/ResetPasswordPage";
import DashboardPage from "./pages/Dashboard/DashboardPage";
import ProfilePage from "./pages/Profile/ProfilePage";

import CalendarPage from "./pages/Calendar/CalendarPage";
import TransactionListPage from "./pages/Transactions/TransactionListPage";
import TagManagementPage from "./pages/Tags/TagManagementPage";
import AccountManagementPage from "./pages/Accounts/AccountManagementPage";
import RecurringTransactionsPage from "./pages/RecurringTransactions/RecurringTransactionsPage";
import PendingApprovalsPage from "./pages/RecurringTransactions/PendingApprovalsPage";

import TestPage from "./pages/Test/TestPage";
import { Toaster } from "@/components/ui/toaster";
import { ThemeProvider } from "./contexts/ThemeContext";
import { mobileService } from "./services/mobileService";
import { ProtectedRoute } from "./components/auth/ProtectedRoute";

function App() {
  useEffect(() => {
    // Initialize mobile service when app starts
    mobileService.initialize();
  }, []);
  return (
    <ThemeProvider>
      <Router>
        <Routes>
          {/* Auth Routes */}
          <Route path="/" element={<Navigate to="/login" replace />} />
          <Route path="/login" element={<LoginPage />} />
          <Route path="/register" element={<RegisterPage />} />
          <Route path="/forgot-password" element={<ForgotPasswordPage />} />
          <Route path="/reset-password" element={<ResetPasswordPage />} />
          {/* Application Routes */}
          <Route path="/dashboard" element={<ProtectedRoute><DashboardPage /></ProtectedRoute>} />
          <Route path="/profile" element={<ProtectedRoute><ProfilePage /></ProtectedRoute>} />
          <Route path="/test" element={<ProtectedRoute><TestPage /></ProtectedRoute>} />
          {/* Placeholder */}
          {/* Transaction Routes */}
          <Route path="/transactions" element={<ProtectedRoute><TransactionListPage /></ProtectedRoute>} />
          
          {/* Recurring Transaction Routes */}
          <Route path="/recurring-transactions" element={<ProtectedRoute><RecurringTransactionsPage /></ProtectedRoute>} />
          <Route path="/recurring-transactions/pending-approvals" element={<ProtectedRoute><PendingApprovalsPage /></ProtectedRoute>} />
          
          {/* Account Routes */}
          <Route path="/accounts" element={<ProtectedRoute><AccountManagementPage /></ProtectedRoute>} />
          
          {/* Tag Routes */}
          <Route path="/tags" element={<ProtectedRoute><TagManagementPage /></ProtectedRoute>} />
          
          <Route path="/calendar" element={<ProtectedRoute><CalendarPage /></ProtectedRoute>} />
          {/* Catch-all */}
          <Route path="*" element={<ProtectedRoute><Navigate to="/dashboard" replace /></ProtectedRoute>} />
        </Routes>
        <Toaster />
      </Router>
    </ThemeProvider>
  );
}

export default App;
