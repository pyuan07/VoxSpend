import React from "react";
import { useTranslation } from "react-i18next";
import { CheckIcon } from "@heroicons/react/24/outline";

/**
 * Hero component for authentication pages displaying VoxSpend product features
 */
const AuthHero: React.FC = () => {
  const { t } = useTranslation();

  return (
    <div className="hidden md:block md:w-1/2 bg-gradient-to-br from-purple-600 via-violet-600 to-blue-500 relative overflow-hidden">
      <div className="absolute top-0 left-0 w-full h-full">
        <div className="absolute top-[15%] left-[10%] w-[70%] h-[70%] bg-pink-300 rounded-full opacity-30"></div>
        <div className="absolute bottom-[10%] right-[10%] w-[50%] h-[60%] bg-green-400 rounded-full opacity-30"></div>
        <div className="absolute top-[40%] right-[20%] w-[30%] h-[30%] bg-blue-400 rounded-full opacity-30"></div>
      </div>

      <div className="relative z-10 h-full flex flex-col justify-center p-12">
        <div className="max-w-md mx-auto">
          <h1 className="text-4xl font-bold text-white mb-6">
            Welcome to VoxSpend
          </h1>

          <p className="text-white text-lg mb-6">
            Track and manage your {t('transactions')} with voice commands. Our platform
            helps you take control of your financial life with ease.
          </p>

          <ul className="text-white space-y-4">
            <li className="flex items-start">
              <CheckIcon className="h-6 w-6 text-white opacity-75 mr-2" />
              <span>Record {t('transactions')} by simply speaking to your device</span>
            </li>
            <li className="flex items-start">
              <CheckIcon className="h-6 w-6 text-white opacity-75 mr-2" />
              <span>Categorize your spending automatically</span>
            </li>
            <li className="flex items-start">
              <CheckIcon className="h-6 w-6 text-white opacity-75 mr-2" />
              <span>Generate insightful reports and analytics</span>
            </li>
            <li className="flex items-start">
              <CheckIcon className="h-6 w-6 text-white opacity-75 mr-2" />
              <span>Set budgets and receive smart alerts</span>
            </li>
          </ul>
        </div>
      </div>
    </div>
  );
};

export default AuthHero;