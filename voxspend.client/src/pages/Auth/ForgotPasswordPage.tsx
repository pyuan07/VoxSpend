import { useAuthStore } from "@/stores/authStore";
import { useState } from "react";
import { Link } from "react-router-dom";

const ForgotPasswordPage = () => {
  const [email, setEmail] = useState("");
  const [submitted, setSubmitted] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const { forgotPassword, isLoading } = useAuthStore();

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);

    try {
      await forgotPassword({ email });
      setSubmitted(true);
    } catch (err) {
      const errorMessage = err instanceof Error ? err.message : "Failed to send reset email";
      setError(errorMessage);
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
              Reset your password
            </h2>
          </div>

          {submitted ? (
            <div className="bg-green-50 border border-green-200 rounded-md p-6 text-center">
              <svg
                className="h-12 w-12 text-green-500 mx-auto mb-4"
                fill="none"
                viewBox="0 0 24 24"
                stroke="currentColor"
              >
                <path
                  strokeLinecap="round"
                  strokeLinejoin="round"
                  strokeWidth={2}
                  d="M5 13l4 4L19 7"
                />
              </svg>
              <h3 className="text-lg font-medium text-gray-900 mb-2">
                Check your email
              </h3>
              <p className="text-gray-600 mb-4">
                We've sent password reset instructions to{" "}
                <strong>{email}</strong>. Please check your inbox and follow the
                link to reset your password.
              </p>
              <Link
                to="/login"
                className="inline-block bg-indigo-600 text-white py-2.5 px-4 rounded-md hover:bg-indigo-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-indigo-500 transition-colors"
              >
                Return to login
              </Link>
            </div>
          ) : (
            <>
              <p className="text-gray-600 mb-6">
                Enter your email address below and we'll send you a link to
                reset your password.
              </p>

              {error && (
                <div className="rounded-md bg-red-50 p-4 mb-4">
                  <div className="flex">
                    <div className="ml-3">
                      <h3 className="text-sm font-medium text-red-800">
                        {error}
                      </h3>
                    </div>
                  </div>
                </div>
              )}

              <form onSubmit={handleSubmit} className="space-y-5">
                <div>
                  <input
                    id="email"
                    name="email"
                    type="email"
                    autoComplete="email"
                    required
                    className="block w-full border border-gray-300 rounded-md px-3 py-2.5 placeholder-gray-400 focus:outline-none focus:ring-2 focus:ring-blue-500 focus:border-blue-500"
                    placeholder="Email address"
                    value={email}
                    onChange={(e) => setEmail(e.target.value)}
                  />
                </div>

                <div>
                  <button
                    type="submit"
                    disabled={isLoading}
                    className="w-full bg-indigo-600 text-white py-2.5 px-4 rounded-md hover:bg-indigo-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-indigo-500 transition-colors"
                  >
                    {isLoading ? "Sending..." : "Send reset link"}
                  </button>
                </div>
              </form>

              <div className="mt-6 text-center text-sm text-gray-500">
                <span>Remember your password? </span>
                <Link to="/login" className="text-blue-600 hover:text-blue-800">
                  Sign in
                </Link>
              </div>
            </>
          )}
        </div>
      </div>

      {/* Right side - VoxSpend Description */}
      <div className="hidden md:block md:w-1/2 bg-gradient-to-br from-purple-600 via-violet-600 to-blue-500 relative overflow-hidden">
        <div className="absolute top-0 left-0 w-full h-full">
          <div className="absolute top-[15%] left-[10%] w-[70%] h-[70%] bg-pink-300 rounded-full opacity-30"></div>
          <div className="absolute bottom-[10%] right-[10%] w-[50%] h-[60%] bg-green-400 rounded-full opacity-30"></div>
          <div className="absolute top-[40%] right-[20%] w-[30%] h-[30%] bg-blue-400 rounded-full opacity-30"></div>
        </div>

        <div className="relative z-10 h-full flex flex-col justify-center p-12">
          <div className="max-w-md mx-auto">
            <h1 className="text-4xl font-bold text-white mb-6">
              Password Recovery
            </h1>

            <p className="text-white text-lg mb-6">
              Forgot your password? No problem. We're here to help you recover
              access to your VoxSpend account quickly and securely.
            </p>

            <ul className="text-white space-y-4">
              <li className="flex items-start">
                <svg
                  className="h-6 w-6 text-white opacity-75 mr-2"
                  fill="none"
                  viewBox="0 0 24 24"
                  stroke="currentColor"
                >
                  <path
                    strokeLinecap="round"
                    strokeLinejoin="round"
                    strokeWidth={2}
                    d="M5 13l4 4L19 7"
                  />
                </svg>
                <span>Quick and secure password reset</span>
              </li>
              <li className="flex items-start">
                <svg
                  className="h-6 w-6 text-white opacity-75 mr-2"
                  fill="none"
                  viewBox="0 0 24 24"
                  stroke="currentColor"
                >
                  <path
                    strokeLinecap="round"
                    strokeLinejoin="round"
                    strokeWidth={2}
                    d="M5 13l4 4L19 7"
                  />
                </svg>
                <span>Email verification for your protection</span>
              </li>
              <li className="flex items-start">
                <svg
                  className="h-6 w-6 text-white opacity-75 mr-2"
                  fill="none"
                  viewBox="0 0 24 24"
                  stroke="currentColor"
                >
                  <path
                    strokeLinecap="round"
                    strokeLinejoin="round"
                    strokeWidth={2}
                    d="M5 13l4 4L19 7"
                  />
                </svg>
                <span>Easy-to-follow instructions</span>
              </li>
              <li className="flex items-start">
                <svg
                  className="h-6 w-6 text-white opacity-75 mr-2"
                  fill="none"
                  viewBox="0 0 24 24"
                  stroke="currentColor"
                >
                  <path
                    strokeLinecap="round"
                    strokeLinejoin="round"
                    strokeWidth={2}
                    d="M5 13l4 4L19 7"
                  />
                </svg>
                <span>24/7 support if you need assistance</span>
              </li>
            </ul>
          </div>
        </div>
      </div>
    </div>
  );
};

export default ForgotPasswordPage;
