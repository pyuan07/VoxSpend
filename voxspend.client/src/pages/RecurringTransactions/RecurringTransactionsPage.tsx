/**
 * Recurring Transactions Page
 * Main page for viewing and managing recurring transactions
 */

import React from 'react';
import { useTranslation } from 'react-i18next';
import { useNavigate, useLocation } from 'react-router-dom';
import { RecurringTransactionsList } from '../../components/recurring-transactions';
import { Card, CardContent } from '../../components/ui/card';
import { Button } from '../../components/ui/button';
import { Calendar, Info, BarChart3, Clock } from 'lucide-react';
import { PageWrapper } from '../../components/common';

const RecurringTransactionsPage: React.FC = () => {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const location = useLocation();

  const tabs = [
    {
      id: 'list',
      name: t('recurring_transactions'),
      icon: Calendar,
      path: '/recurring-transactions',
    },
    {
      id: 'pending',
      name: t('pending_approvals'),
      icon: Clock,
      path: '/recurring-transactions/pending-approvals',
    },
  ];

  const isActiveTab = (path: string) => location.pathname === path;

  return (
    <PageWrapper>
      <div className="container mx-auto px-2 sm:px-4 py-4 sm:py-6 space-y-4 sm:space-y-6">
        {/* Page Header - Mobile responsive */}
        <div className="flex items-start justify-between">
          <div>
            <h1 className="text-2xl sm:text-3xl font-bold text-foreground flex items-center space-x-2 sm:space-x-3">
              <Calendar className="w-6 h-6 sm:w-8 sm:h-8 text-blue-600" />
              <span>{t('recurring_transactions')}</span>
            </h1>
            <p className="text-muted-foreground mt-2 text-sm sm:text-base">
              {t('manage_recurring_transactions')}
            </p>
          </div>
        </div>

        {/* Tab Navigation - Mobile responsive */}
        <Card>
          <CardContent className="p-0">
            <div className="flex border-b border-gray-200 dark:border-gray-700">
              {tabs.map((tab) => {
                const Icon = tab.icon;
                return (
                  <Button
                    key={tab.id}
                    variant="ghost"
                    className={`flex-1 rounded-none border-b-2 px-2 sm:px-6 py-3 sm:py-4 text-xs sm:text-sm ${
                      isActiveTab(tab.path)
                        ? 'border-blue-500 text-blue-600 bg-blue-50 dark:bg-blue-950/20'
                        : 'border-transparent text-gray-500 hover:text-gray-700 hover:border-gray-300'
                    }`}
                    onClick={() => navigate(tab.path)}
                  >
                    <Icon className="w-4 h-4 sm:w-5 sm:h-5 mr-1 sm:mr-2" />
                    <span className="hidden sm:inline">{tab.name}</span>
                    <span className="sm:hidden">{tab.id === 'list' ? 'List' : 'Pending'}</span>
                  </Button>
                );
              })}
            </div>
          </CardContent>
        </Card>

        {/* Info Card - Mobile responsive */}
        <Card className="bg-blue-50 border-blue-200 dark:bg-blue-950/20 dark:border-blue-800">
          <CardContent className="p-3 sm:p-4">
            <div className="flex items-start space-x-2 sm:space-x-3">
              <Info className="w-4 h-4 sm:w-5 sm:h-5 text-blue-600 mt-0.5 flex-shrink-0" />
              <div>
                <h3 className="font-medium text-blue-900 dark:text-blue-100 mb-1 text-sm sm:text-base">
                  {t('recurring_info_title')}
                </h3>
                <p className="text-xs sm:text-sm text-blue-800 dark:text-blue-200">
                  {t('recurring_info_description')}
                </p>
              </div>
            </div>
          </CardContent>
        </Card>

        {/* Recurring Transactions List */}
        <RecurringTransactionsList />
      </div>
    </PageWrapper>
  );
};

export default RecurringTransactionsPage;