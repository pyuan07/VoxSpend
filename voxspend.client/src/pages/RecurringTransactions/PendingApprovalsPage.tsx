/**
 * Pending Approvals Page
 * Dedicated page for managing pending recurring transaction approvals
 */

import React from 'react';
import { useTranslation } from 'react-i18next';
import { useNavigate, useLocation } from 'react-router-dom';
import { PendingApprovals } from '../../components/recurring-transactions';
import { Card, CardContent } from '../../components/ui/card';
import { Button } from '../../components/ui/button';
import { AlertCircle, Clock, Calendar, BarChart3 } from 'lucide-react';
import { PageWrapper } from '../../components/common';

const PendingApprovalsPage: React.FC = () => {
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
      <div className="container mx-auto px-4 py-6 space-y-6">
        {/* Page Header */}
        <div className="flex items-center justify-between">
          <div>
            <h1 className="text-3xl font-bold text-foreground flex items-center space-x-3">
              <Clock className="w-8 h-8 text-orange-600" />
              <span>{t('pending_approvals')}</span>
            </h1>
            <p className="text-muted-foreground mt-2">
              {t('manage_pending_approvals')}
            </p>
          </div>
        </div>

        {/* Tab Navigation */}
        <Card>
          <CardContent className="p-0">
            <div className="flex border-b border-gray-200 dark:border-gray-700">
              {tabs.map((tab) => {
                const Icon = tab.icon;
                return (
                  <Button
                    key={tab.id}
                    variant="ghost"
                    className={`flex-1 rounded-none border-b-2 px-6 py-4 ${
                      isActiveTab(tab.path)
                        ? 'border-blue-500 text-blue-600 bg-blue-50 dark:bg-blue-950/20'
                        : 'border-transparent text-gray-500 hover:text-gray-700 hover:border-gray-300'
                    }`}
                    onClick={() => navigate(tab.path)}
                  >
                    <Icon className="w-5 h-5 mr-2" />
                    {tab.name}
                  </Button>
                );
              })}
            </div>
          </CardContent>
        </Card>

        {/* Info Card */}
        <Card className="bg-orange-50 border-orange-200 dark:bg-orange-950/20 dark:border-orange-800">
          <CardContent className="p-4">
            <div className="flex items-start space-x-3">
              <Clock className="w-5 h-5 text-orange-600 mt-0.5 flex-shrink-0" />
              <div>
                <h3 className="font-medium text-orange-900 dark:text-orange-100 mb-1">
                  {t('pending_info_title')}
                </h3>
                <p className="text-sm text-orange-800 dark:text-orange-200">
                  {t('pending_info_description')}
                </p>
              </div>
            </div>
          </CardContent>
        </Card>

        {/* Pending Approvals Component */}
        <PendingApprovals showBulkActions={true} />
      </div>
    </PageWrapper>
  );
};

export default PendingApprovalsPage;