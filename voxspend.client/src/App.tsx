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
import AssistantPage from "./pages/Assistant/AssistantPage";
import TransactionListPage from "./pages/Transactions/TransactionListPage";
import TagManagementPage from "./pages/Tags/TagManagementPage";
import CategoriesPage from "./pages/Categories/CategoriesPage";
import AccountManagementPage from "./pages/Accounts/AccountManagementPage";
import RecurringTransactionsPage from "./pages/RecurringTransactions/RecurringTransactionsPage";
import BudgetsPage from "./pages/Budgets/BudgetsPage";
import ReportsPage from "./pages/Reports/ReportsPage";
import OnboardingPage from "./pages/Onboarding/OnboardingPage";

import { Toaster } from "@/components/ui/toaster";
import { ThemeProvider } from "./contexts/ThemeContext";
import { mobileService } from "./services/mobileService";
import { ProtectedRoute } from "./components/auth/ProtectedRoute";
import { ErrorBoundary } from "./components/common/ErrorBoundary";
import { UpdatePrompt } from "./components/common/UpdatePrompt";

function App() {
  useEffect(() => {
    void mobileService.initialize();
  }, []);

  return (
    <ThemeProvider>
      <Router>
        <Routes>
          {/* Auth Routes */}
          <Route path="/" element={<Navigate to="/login" replace />} />
          <Route path="/login" element={<ErrorBoundary><LoginPage /></ErrorBoundary>} />
          <Route path="/register" element={<ErrorBoundary><RegisterPage /></ErrorBoundary>} />
          <Route path="/forgot-password" element={<ErrorBoundary><ForgotPasswordPage /></ErrorBoundary>} />
          <Route path="/reset-password" element={<ErrorBoundary><ResetPasswordPage /></ErrorBoundary>} />

          {/* Application Routes */}
          <Route path="/onboarding" element={<ProtectedRoute><ErrorBoundary><OnboardingPage /></ErrorBoundary></ProtectedRoute>} />
          <Route path="/dashboard" element={<ProtectedRoute><ErrorBoundary><DashboardPage /></ErrorBoundary></ProtectedRoute>} />
          <Route path="/profile" element={<ProtectedRoute><ErrorBoundary><ProfilePage /></ErrorBoundary></ProtectedRoute>} />

          {/* Transaction Routes */}
          <Route path="/transactions" element={<ProtectedRoute><ErrorBoundary><TransactionListPage /></ErrorBoundary></ProtectedRoute>} />

          {/* Recurring Transaction Routes */}
          <Route path="/recurring" element={<ProtectedRoute><ErrorBoundary><RecurringTransactionsPage /></ErrorBoundary></ProtectedRoute>} />

          {/* Account Routes */}
          <Route path="/accounts" element={<ProtectedRoute><ErrorBoundary><AccountManagementPage /></ErrorBoundary></ProtectedRoute>} />

          {/* Tag Routes */}
          <Route path="/categories" element={<ProtectedRoute><ErrorBoundary><CategoriesPage /></ErrorBoundary></ProtectedRoute>} />
          <Route path="/tags" element={<ProtectedRoute><ErrorBoundary><TagManagementPage /></ErrorBoundary></ProtectedRoute>} />

          {/* Budget Routes */}
          <Route path="/budgets" element={<ProtectedRoute><ErrorBoundary><BudgetsPage /></ErrorBoundary></ProtectedRoute>} />
          <Route path="/reports" element={<ProtectedRoute><ErrorBoundary><ReportsPage /></ErrorBoundary></ProtectedRoute>} />

          <Route path="/calendar" element={<ProtectedRoute><ErrorBoundary><CalendarPage /></ErrorBoundary></ProtectedRoute>} />
          <Route path="/assistant" element={<ProtectedRoute><ErrorBoundary><AssistantPage /></ErrorBoundary></ProtectedRoute>} />

          {/* Catch-all */}
          <Route path="*" element={<ProtectedRoute><Navigate to="/dashboard" replace /></ProtectedRoute>} />
        </Routes>
        <Toaster />
        <UpdatePrompt />
      </Router>
    </ThemeProvider>
  );
}

export default App;
