import React from 'react';
import { useTranslation } from 'react-i18next';
import { useTheme } from '../../contexts/ThemeContext';
import { Button } from './button';
import { SunIcon, MoonIcon } from '@heroicons/react/24/outline';

export const ThemeToggle: React.FC = () => {
  const { theme, toggleTheme } = useTheme();
  const { t } = useTranslation();

  return (
    <Button
      variant="outline"
      size="sm"
      onClick={toggleTheme}
      className="flex items-center space-x-2"
      aria-label={theme === 'light' ? t('darkMode') : t('lightMode')}
    >
      {theme === 'light' ? (
        <>
          <MoonIcon className="h-4 w-4" />
          <span className="hidden sm:inline">{t('darkMode')}</span>
        </>
      ) : (
        <>
          <SunIcon className="h-4 w-4" />
          <span className="hidden sm:inline">{t('lightMode')}</span>
        </>
      )}
    </Button>
  );
};