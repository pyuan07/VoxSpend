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
import { Clock, Calendar } from 'lucide-react';
import { PageWrapper } from '../../components/common';
import { PageHeader } from "@/components/ui/page-header";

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
        <PageHeader title={t('pending_approvals')} description={t('manage_pending_approvals')} className="mb-0" />

        {/* Tab Navigation */}
        <Card>
          <CardContent className="p-0">
            <div className="flex border-b border-border">
              {tabs.map((tab) => {
                const Icon = tab.icon;
                return (
                  <Button
                    key={tab.id}
                    variant="ghost"
                    className={`flex-1 rounded-none border-b-2 px-6 py-4 ${
                      isActiveTab(tab.path)
                        ? 'border-primary text-primary bg-primary/10'
                        : 'border-transparent text-muted-foreground hover:text-foreground hover:border-input'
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
        <Card className="bg-warning/10 border-warning/30">
          <CardContent className="p-4">
            <div className="flex items-start space-x-3">
              <Clock className="w-5 h-5 text-warning mt-0.5 flex-shrink-0" />
              <div>
                <h3 className="font-medium text-warning mb-1">
                  {t('pending_info_title')}
                </h3>
                <p className="text-sm text-warning">
                  {t('pending_info_description')}
                </p>
              </div>
            </div>
          </CardContent>
        </Card>

        {/* Pending Approvals Component */}
        <PendingApprovals />
      </div>
    </PageWrapper>
  );
};

export default PendingApprovalsPage;