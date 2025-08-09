import { useState, useEffect } from "react";
import { useNavigate, Link, useSearchParams } from "react-router-dom";
import AuthHero from "../../components/auth/AuthHero";
import { ExclamationCircleIcon } from "@heroicons/react/24/outline";
import { useAuthStore } from "@/stores/authStore";
import { useToast } from "@/hooks/use-toast";

const LoginPage = () => {
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const { toast } = useToast();
  const login = useAuthStore((state) => state.login);
  const getGoogleAuthUrl = useAuthStore((state) => state.getGoogleAuthUrl);
  const handleGoogleCallback = useAuthStore((state) => state.handleGoogleCallback);
  const isLoading = useAuthStore((state) => state.isLoading);
  const [error, setError] = useState<string | null>(null);

  const [formData, setFormData] = useState({
    email: "",
    password: "",
  });

  // Handle Google OAuth callback
  useEffect(() => {
    const code = searchParams.get("code");
    const error = searchParams.get("error");
    
    // Handle OAuth error responses
    if (error) {
      const errorDescription = searchParams.get("error_description") || "OAuth authentication failed";
      console.error("OAuth error:", error, errorDescription);
      toast({
        title: "Authentication Error",
        description: errorDescription,
        variant: "destructive",
      });
      // Clean up URL
      navigate("/login", { replace: true });
      return;
    }
    
    // Handle successful OAuth callback
    if (code) {
      const redirectUri = `${window.location.origin}/login`;
      handleGoogleCallback(code, redirectUri)
        .then(() => {
          toast({
            title: "Success!",
            description: "You have successfully logged in with Google.",
            variant: "success",
          });
          // Navigate to dashboard without replacing history to allow back navigation
          navigate("/dashboard");
        })
        .catch((error) => {
          console.error("Google authentication failed:", error);
          toast({
            title: "Error",
            description: error?.message || "Failed to authenticate with Google. Please try again.",
            variant: "destructive",
          });
          // Clean up URL on error
          navigate("/login", { replace: true });
        });
    }
  }, [searchParams, handleGoogleCallback, navigate, toast]);

  const handleChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const { name, value } = e.target;
    setFormData({ 
      ...formData, 
      [name]: value 
    });
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    try {
      await login({ email: formData.email, password: formData.password });
      toast({
        title: "Success!",
        description: "You have successfully logged in.",
        variant: "success",
      });
      navigate("/dashboard");
    } catch (error) {
      const errorMessage = error instanceof Error ? error.message : "Login failed. Please try again.";
      setError(errorMessage);
      toast({
        title: "Error",
        description: errorMessage,
        variant: "destructive",
      });
    }
  };

  const handleGoogleLogin = async () => {
    try {
      const redirectUri = `${window.location.origin}/login`;
      const url = await getGoogleAuthUrl(redirectUri);
      
      // Validate URL before redirecting
      if (!url || !url.includes('accounts.google.com')) {
        throw new Error('Invalid Google authentication URL received');
      }
      
      window.location.href = url;
    } catch (error) {
      console.error("Failed to get Google auth URL:", error);
      toast({
        title: "Error",
        description: error instanceof Error ? error.message : "Failed to initiate Google login. Please try again.",
        variant: "destructive",
      });
    }
  };

  return (
    <div className="flex flex-col md:flex-row min-h-screen">
      {/* Left side - Form */}
      <div className="w-full md:w-1/2 flex items-center justify-center bg-white p-8 md:p-12">
        <div className="w-full max-w-md">
          <div className="flex items-center justify-center mb-6">
            <span className="text-yellow-500 text-3xl mr-2">💹</span>
            <h2 className="text-2xl font-semibold text-gray-900">
              Sign in to VoxSpend
            </h2>
          </div>

          {/* Social Login Buttons */}
          <div className="flex flex-col gap-3 mb-6">
            <button
              onClick={handleGoogleLogin}
              className="flex items-center justify-center bg-white border border-gray-300 rounded-md py-2 px-4 text-gray-700 hover:bg-gray-50 transition-colors"
            >
              <img
                src="/images/google-icon.svg"
                alt="Google"
                className="w-5 h-5 mr-2"
              />
              Sign in with Google
            </button>
            <button className="flex items-center justify-center bg-[#1DA1F2] text-white rounded-md py-2 px-4 hover:bg-[#1a8cd8] transition-colors">
              <img
                src="/images/twitter-icon.svg"
                alt="Twitter"
                className="w-5 h-5 mr-2"
              />
              Sign in with Twitter
            </button>
          </div>

          <div className="relative flex items-center justify-center mb-6">
            <div className="flex-grow border-t border-gray-300"></div>
            <span className="flex-shrink mx-4 text-gray-500 text-sm">Or</span>
            <div className="flex-grow border-t border-gray-300"></div>
          </div>

          {error && (
            <div className="rounded-md bg-red-50 p-4 mb-4">
              <div className="flex">
                <ExclamationCircleIcon className="h-5 w-5 text-red-400 mr-2" />
                <div>
                  <h3 className="text-sm font-medium text-red-800">{error}</h3>
                </div>
              </div>
            </div>
          )}

          <form onSubmit={handleSubmit} className="space-y-5">
            <div>
              <input
                id="email-address"
                name="email"
                type="email"
                autoComplete="email"
                required
                className="block w-full border border-gray-300 rounded-md px-3 py-2.5 placeholder-gray-400 focus:outline-none focus:ring-2 focus:ring-blue-500 focus:border-blue-500"
                placeholder="Email address"
                value={formData.email}
                onChange={handleChange}
              />
            </div>

            <div>
              <input
                id="password"
                name="password"
                type="password"
                autoComplete="current-password"
                required
                className="block w-full border border-gray-300 rounded-md px-3 py-2.5 placeholder-gray-400 focus:outline-none focus:ring-2 focus:ring-blue-500 focus:border-blue-500"
                placeholder="Password"
                value={formData.password}
                onChange={handleChange}
              />
            </div>

            <div className="flex items-center justify-end">

              <div className="text-sm">
                <Link
                  to="/forgot-password"
                  className="text-blue-600 hover:text-blue-800 transition-colors"
                >
                  Forgot your password?
                </Link>
              </div>
            </div>

            <div>
              <button
                type="submit"
                disabled={isLoading}
                className="w-full bg-indigo-600 text-white py-2.5 px-4 rounded-md hover:bg-indigo-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-indigo-500 transition-colors"
              >
                {isLoading ? "Signing in..." : "Sign in"}
              </button>
            </div>
          </form>

          <div className="mt-6 text-center text-sm text-gray-500">
            <span>Don't have an account? </span>
            <Link to="/register" className="text-blue-600 hover:text-blue-800">
              Sign up
            </Link>
          </div>
        </div>
      </div>

      {/* Right side - VoxSpend Description */}
      <AuthHero />
    </div>
  );
};

export default LoginPage;
