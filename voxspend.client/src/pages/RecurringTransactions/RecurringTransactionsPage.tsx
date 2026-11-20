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
import { Calendar, Info, Clock } from 'lucide-react';
import { PageWrapper } from '../../components/common';
import { PageHeader } from "@/components/ui/page-header";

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
        <PageHeader title={t('recurring_transactions')} description={t('manage_recurring_transactions')} className="mb-0" />

        {/* Tab Navigation - Mobile responsive */}
        <Card>
          <CardContent className="p-0">
            <div className="flex border-b border-border">
              {tabs.map((tab) => {
                const Icon = tab.icon;
                return (
                  <Button
                    key={tab.id}
                    variant="ghost"
                    className={`flex-1 rounded-none border-b-2 px-2 sm:px-6 py-3 sm:py-4 text-xs sm:text-sm ${
                      isActiveTab(tab.path)
                        ? 'border-primary text-primary bg-primary/10'
                        : 'border-transparent text-muted-foreground hover:text-foreground hover:border-input'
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
        <Card className="bg-primary/10 border-primary/30">
          <CardContent className="p-3 sm:p-4">
            <div className="flex items-start space-x-2 sm:space-x-3">
              <Info className="w-4 h-4 sm:w-5 sm:h-5 text-primary mt-0.5 flex-shrink-0" />
              <div>
                <h3 className="font-medium text-primary mb-1 text-sm sm:text-base">
                  {t('recurring_info_title')}
                </h3>
                <p className="text-xs sm:text-sm text-primary">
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