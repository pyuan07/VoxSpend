import React from "react";
import { useTranslation } from "react-i18next";
import { CheckIcon, CurrencyDollarIcon, ChartBarIcon, MicrophoneIcon } from "@heroicons/react/24/outline";

/**
 * Hero component for authentication pages displaying VoxSpend product features
 */
const AuthHero: React.FC = () => {
  const { t } = useTranslation();

  return (
    <div className="hidden md:block md:w-1/2 bg-gradient-to-br from-emerald-700 via-teal-700 to-cyan-700 relative overflow-hidden">
      {/* Floating financial elements */}
      <div className="absolute top-0 left-0 w-full h-full">
        {/* Currency symbols and financial icons */}
        <div className="absolute top-[10%] left-[15%] text-emerald-300 opacity-40 text-6xl font-bold">$</div>
        <div className="absolute top-[30%] right-[10%] text-teal-300 opacity-35 text-4xl font-bold">€</div>
        <div className="absolute bottom-[25%] left-[20%] text-cyan-300 opacity-40 text-5xl font-bold">£</div>
        
        {/* Floating geometric shapes */}
        <div className="absolute top-[20%] right-[25%] w-16 h-16 border-2 border-white/40 rounded-lg rotate-12"></div>
        <div className="absolute bottom-[15%] right-[15%] w-12 h-12 bg-emerald-300/40 rounded-full"></div>
        <div className="absolute top-[60%] left-[10%] w-20 h-20 border-2 border-teal-200/40 rounded-full"></div>
        
        {/* Chart-like elements */}
        <div className="absolute top-[45%] right-[35%] flex space-x-1">
          <div className="w-2 h-8 bg-white/40 rounded"></div>
          <div className="w-2 h-12 bg-white/45 rounded"></div>
          <div className="w-2 h-6 bg-white/40 rounded"></div>
          <div className="w-2 h-16 bg-white/50 rounded"></div>
        </div>
      </div>

      {/* Dark overlay for better text contrast */}
      <div className="absolute inset-0 bg-black/15"></div>

      <div className="relative z-10 h-full flex flex-col justify-center p-12">
        <div className="max-w-md mx-auto">
          {/* Icon and branding */}
          <div className="flex items-center mb-8">
            <div className="w-12 h-12 bg-white/20 rounded-xl flex items-center justify-center mr-4">
              <MicrophoneIcon className="h-6 w-6 text-white" />
            </div>
            <h1 className="text-4xl font-bold text-white drop-shadow-lg">
              VoxSpend
            </h1>
          </div>

          <h2 className="text-2xl font-semibold text-white drop-shadow-md mb-4">
            Smart Voice-Powered Expense Tracking
          </h2>

          <p className="text-white/95 text-lg mb-8 leading-relaxed drop-shadow-sm">
            Transform how you manage your finances with intelligent voice commands. 
            Track expenses, analyze spending, and take control of your financial future.
          </p>

          <ul className="text-white space-y-5">
            <li className="flex items-start group">
              <div className="w-8 h-8 bg-emerald-400/20 rounded-lg flex items-center justify-center mr-4 mt-0.5">
                <MicrophoneIcon className="h-4 w-4 text-emerald-200" />
              </div>
              <span className="text-white drop-shadow-sm">Voice-to-transaction recording in seconds</span>
            </li>
            <li className="flex items-start group">
              <div className="w-8 h-8 bg-teal-400/20 rounded-lg flex items-center justify-center mr-4 mt-0.5">
                <ChartBarIcon className="h-4 w-4 text-teal-200" />
              </div>
              <span className="text-white drop-shadow-sm">AI-powered automatic categorization</span>
            </li>
            <li className="flex items-start group">
              <div className="w-8 h-8 bg-cyan-400/20 rounded-lg flex items-center justify-center mr-4 mt-0.5">
                <ChartBarIcon className="h-4 w-4 text-cyan-200" />
              </div>
              <span className="text-white drop-shadow-sm">Beautiful analytics and spending insights</span>
            </li>
            <li className="flex items-start group">
              <div className="w-8 h-8 bg-emerald-400/20 rounded-lg flex items-center justify-center mr-4 mt-0.5">
                <CurrencyDollarIcon className="h-4 w-4 text-emerald-200" />
              </div>
              <span className="text-white drop-shadow-sm">Smart budgets with intelligent alerts</span>
            </li>
          </ul>

          {/* Trust indicators */}
          <div className="mt-10 pt-8 border-t border-white/20">
            <p className="text-white/60 text-sm">
              Join thousands of users managing their finances smarter
            </p>
          </div>
        </div>
      </div>
    </div>
  );
};

export default AuthHero;