import { Suspense, lazy, useEffect } from "react";
import {
  BrowserRouter as Router,
  Routes,
  Route,
  Navigate,
} from "react-router-dom";

const LoginPage = lazy(() => import("./pages/Auth/LoginPage"));
const RegisterPage = lazy(() => import("./pages/Auth/RegisterPage"));
const DemoPage = lazy(() => import("./pages/Auth/DemoPage"));
const ForgotPasswordPage = lazy(() => import("./pages/Auth/ForgotPasswordPage"));
const ResetPasswordPage = lazy(() => import("./pages/Auth/ResetPasswordPage"));
const LegalPage = lazy(() => import("./pages/Legal/LegalPage"));
const DashboardPage = lazy(() => import("./pages/Dashboard/DashboardPage"));
const ProfilePage = lazy(() => import("./pages/Profile/ProfilePage"));
const CalendarPage = lazy(() => import("./pages/Calendar/CalendarPage"));
const AssistantPage = lazy(() => import("./pages/Assistant/AssistantPage"));
const TransactionListPage = lazy(() => import("./pages/Transactions/TransactionListPage"));
const TagManagementPage = lazy(() => import("./pages/Tags/TagManagementPage"));
const CategoriesPage = lazy(() => import("./pages/Categories/CategoriesPage"));
const AccountManagementPage = lazy(() => import("./pages/Accounts/AccountManagementPage"));
const RecurringTransactionsPage = lazy(() => import("./pages/RecurringTransactions/RecurringTransactionsPage"));
const BudgetsPage = lazy(() => import("./pages/Budgets/BudgetsPage"));
const ReportsPage = lazy(() => import("./pages/Reports/ReportsPage"));
const OnboardingPage = lazy(() => import("./pages/Onboarding/OnboardingPage"));

const PageFallback = (
  <output className="flex min-h-screen items-center justify-center" aria-label="Loading">
    <div className="h-8 w-8 animate-spin rounded-full border-4 border-primary border-t-transparent" />
  </output>
);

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
        <Suspense fallback={PageFallback}>
          <Routes>
          {/* Auth Routes */}
          <Route path="/" element={<Navigate to="/dashboard" replace />} />
          <Route path="/login" element={<ErrorBoundary><LoginPage /></ErrorBoundary>} />
          <Route path="/register" element={<ErrorBoundary><RegisterPage /></ErrorBoundary>} />
          <Route path="/demo" element={<ErrorBoundary><DemoPage /></ErrorBoundary>} />
          <Route path="/forgot-password" element={<ErrorBoundary><ForgotPasswordPage /></ErrorBoundary>} />
          <Route path="/reset-password" element={<ErrorBoundary><ResetPasswordPage /></ErrorBoundary>} />

          <Route path="/terms" element={<ErrorBoundary><LegalPage document="terms" /></ErrorBoundary>} />
          <Route path="/privacy" element={<ErrorBoundary><LegalPage document="privacy" /></ErrorBoundary>} />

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
        </Suspense>
        <Toaster />
        <UpdatePrompt />
      </Router>
    </ThemeProvider>
  );
}

export default App;
