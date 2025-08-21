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
          <Route path="/dashboard" element={<DashboardPage />} />
          <Route path="/profile" element={<ProfilePage />} />
          <Route path="/test" element={<TestPage />} />
          {/* Placeholder */}
          {/* Transaction Routes */}
          <Route path="/transactions" element={<TransactionListPage />} />
          
          {/* Recurring Transaction Routes */}
          <Route path="/recurring-transactions" element={<RecurringTransactionsPage />} />
          <Route path="/recurring-transactions/pending-approvals" element={<PendingApprovalsPage />} />
          
          {/* Account Routes */}
          <Route path="/accounts" element={<AccountManagementPage />} />
          
          {/* Tag Routes */}
          <Route path="/tags" element={<TagManagementPage />} />
          
          <Route path="/calendar" element={<CalendarPage />} />
          {/* Catch-all */}
          <Route path="*" element={<Navigate to="/dashboard" replace />} />
        </Routes>
        <Toaster />
      </Router>
    </ThemeProvider>
  );
}

export default App;
