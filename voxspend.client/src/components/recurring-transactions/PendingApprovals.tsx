/**
 * Pending Approvals Component
 * Displays and manages pending recurring transaction executions that need approval
 */

import React, { useEffect, useState } from 'react';
import { format } from 'date-fns';
import { useTranslation } from 'react-i18next';
import { useRecurringTransactionStore } from '../../stores/recurringTransactionStore';
import {
  RecurringTransactionExecution,
  ApproveExecutionRequest,
  RejectExecutionRequest,
} from '../../types';
import { Card, CardContent, CardHeader, CardTitle } from '../ui/card';
import { Button } from '../ui/button';
import { Badge } from '../ui/badge';
import { Input } from '../ui/input';
import { Textarea } from '../ui/textarea';
import { Checkbox } from '../ui/checkbox';
import { LoadingState } from '../ui/loading-state';
import { ErrorState } from '../ui/error-state';
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
} from '../ui/dialog';
import {
  AlertCircle,
  CheckCircle,
  XCircle,
  Calendar,
  DollarSign,
  Clock,
  Eye,
} from 'lucide-react';
import { formatCrossCurrencyDisplay } from '../../lib/currencyDisplay';
import { renderIcon } from '../../lib/iconRenderer';

interface PendingApprovalsProps {
  className?: string;
  maxItems?: number;
}

export const PendingApprovals: React.FC<PendingApprovalsProps> = ({
  className = '',
  maxItems,
}) => {
  const { t } = useTranslation();
  const [showApproveModal, setShowApproveModal] = useState(false);
  const [showRejectModal, setShowRejectModal] = useState(false);
  const [currentExecution, setCurrentExecution] = useState<RecurringTransactionExecution | null>(null);
  const [approvalData, setApprovalData] = useState<ApproveExecutionRequest>({
    executeImmediately: false,
    notes: '',
  });
  const [rejectionData, setRejectionData] = useState<RejectExecutionRequest>({
    reason: '',
    pauseRecurringTransaction: false,
  });
  const [isProcessing, setIsProcessing] = useState(false);

  const {
    pendingApprovals,
    isLoading,
    error,
    fetchPendingApprovals,
    approveExecution,
    rejectExecution,
    clearError,
  } = useRecurringTransactionStore();

  // Fetch pending approvals on mount
  useEffect(() => {
    fetchPendingApprovals();
  }, [fetchPendingApprovals]);

  const displayedExecutions = maxItems 
    ? pendingApprovals.slice(0, maxItems)
    : pendingApprovals;


  const handleApproveClick = (execution: RecurringTransactionExecution) => {
    setCurrentExecution(execution);
    setApprovalData({
      executeImmediately: false,
      notes: '',
      modifiedAmount: execution.executedAmount || execution.recurringTransaction?.amount,
    });
    setShowApproveModal(true);
  };

  const handleRejectClick = (execution: RecurringTransactionExecution) => {
    setCurrentExecution(execution);
    setRejectionData({
      reason: '',
      pauseRecurringTransaction: false,
    });
    setShowRejectModal(true);
  };

  const handleApprove = async () => {
    if (!currentExecution) return;
    
    setIsProcessing(true);
    try {
      await approveExecution(currentExecution.id, approvalData);
      setShowApproveModal(false);
      setCurrentExecution(null);
      setApprovalData({ executeImmediately: false, notes: '' });
    } catch (error) {
      console.error('Failed to approve execution:', error);
    } finally {
      setIsProcessing(false);
    }
  };

  const handleReject = async () => {
    if (!currentExecution) return;
    
    setIsProcessing(true);
    try {
      await rejectExecution(currentExecution.id, rejectionData);
      setShowRejectModal(false);
      setCurrentExecution(null);
      setRejectionData({ reason: '', pauseRecurringTransaction: false });
    } catch (error) {
      console.error('Failed to reject execution:', error);
    } finally {
      setIsProcessing(false);
    }
  };


  const formatAmount = (amount: number, currency: string) => {
    const display = formatCrossCurrencyDisplay(amount, currency, null, null, null);
    return display.primary;
  };

  if (error) {
    return (
      <ErrorState
        message={error}
        onRetry={() => {
          clearError();
          fetchPendingApprovals();
        }}
      />
    );
  }

  return (
    <div className={`space-y-4 ${className}`}>
      <Card>
        <CardHeader className="flex flex-row items-center justify-between">
          <CardTitle className="flex items-center space-x-2">
            <AlertCircle className="w-5 h-5 text-warning" />
            <span>{t('recurringTransactions.pendingApprovals.title')}</span>
            {pendingApprovals.length > 0 && (
              <Badge variant="outline" className="text-warning border-warning">
                {pendingApprovals.length}
              </Badge>
            )}
          </CardTitle>

        </CardHeader>

        {isLoading && <LoadingState message={t('recurringTransactions.pendingApprovals.loading')} />}

        {!isLoading && pendingApprovals.length === 0 && (
          <CardContent>
            <div className="text-center py-12">
              <CheckCircle className="w-12 h-12 mx-auto text-success mb-4" />
              <h3 className="text-lg font-medium text-foreground mb-2">
                {t('recurringTransactions.pendingApprovals.empty.title')}
              </h3>
              <p className="text-muted-foreground">
                {t('recurringTransactions.pendingApprovals.empty.description')}
              </p>
            </div>
          </CardContent>
        )}

        {!isLoading && displayedExecutions.length > 0 && (
          <>

            <CardContent className="pt-0 space-y-4">
              {displayedExecutions.map((execution) => (
                <Card key={execution.id} className="bg-warning/10 border-warning/30">
                  <CardContent className="p-4">
                    <div className="flex items-start justify-between">
                      <div className="flex items-start space-x-4 flex-1">
                        {/* Transaction Icon */}
                        <div
                          className="w-12 h-12 rounded-full flex items-center justify-center text-white text-lg font-semibold flex-shrink-0"
                          style={{ backgroundColor: '#f59e0b' }}
                        >
                          {execution.recurringTransaction?.categoryName
                            ? renderIcon(execution.recurringTransaction.categoryIcon || '', execution.recurringTransaction.type || 0, 'w-6 h-6')
                            : <DollarSign className="w-6 h-6" />
                          }
                        </div>

                        {/* Transaction Details */}
                        <div className="flex-1 min-w-0">
                          <div className="flex items-center space-x-2 mb-2">
                            <h3 className="font-semibold text-foreground">
                              {execution.recurringTransaction?.name || t('common.unknown')}
                            </h3>
                            <Badge className="bg-warning/15 text-warning">
                              <Clock className="w-3 h-3 mr-1" />
                              {t('recurringTransactions.executionStatus.pending')}
                            </Badge>
                          </div>

                          <p className="text-muted-foreground mb-2 line-clamp-1">
                            {execution.recurringTransaction?.description}
                          </p>

                          <div className="flex flex-wrap items-center gap-4 text-sm text-muted-foreground">
                            <div className="flex items-center space-x-1">
                              <Calendar className="w-4 h-4" />
                              <span>
                                {t('recurringTransactions.scheduledFor')}: {' '}
                                {format(new Date(execution.scheduledDate), 'MMM dd, yyyy')}
                              </span>
                            </div>

                            <div className="flex items-center space-x-1">
                              <span>
                                {execution.recurringTransaction?.categoryName || t('common.unknown')}
                              </span>
                            </div>
                          </div>

                          {execution.notes && (
                            <div className="mt-2 p-2 bg-card rounded text-sm text-muted-foreground">
                              {execution.notes}
                            </div>
                          )}
                        </div>
                      </div>

                      {/* Amount and Actions */}
                      <div className="flex flex-col items-end space-y-3">
                        <div className="text-right">
                          <p className="text-2xl font-bold text-warning">
                            {execution.executedAmount
                              ? formatAmount(execution.executedAmount, execution.recurringTransaction?.currency || 'USD')
                              : formatAmount(execution.recurringTransaction?.amount || 0, execution.recurringTransaction?.currency || 'USD')
                            }
                          </p>
                        </div>

                        <div className="flex space-x-2">
                          <Button
                            size="sm"
                            onClick={() => handleApproveClick(execution)}
                            className="bg-success hover:bg-success/90 text-success-foreground"
                          >
                            <CheckCircle className="w-4 h-4 mr-1" />
                            {t('recurringTransactions.actions.approve')}
                          </Button>
                          <Button
                            size="sm"
                            variant="outline"
                            onClick={() => handleRejectClick(execution)}
                            className="text-destructive border-destructive hover:bg-destructive/10"
                          >
                            <XCircle className="w-4 h-4 mr-1" />
                            {t('recurringTransactions.actions.reject')}
                          </Button>
                        </div>
                      </div>
                    </div>
                  </CardContent>
                </Card>
              ))}

              {maxItems && pendingApprovals.length > maxItems && (
                <div className="text-center py-4">
                  <p className="text-sm text-muted-foreground mb-2">
                    {t('recurringTransactions.pendingApprovals.showingCount', {
                      showing: maxItems,
                      total: pendingApprovals.length,
                    })}
                  </p>
                  <Button
                    variant="outline"
                    size="sm"
                    onClick={() => {
                      // Navigate to full pending approvals page
                      window.location.href = '/recurring-transactions/approvals';
                    }}
                  >
                    <Eye className="w-4 h-4 mr-1" />
                    {t('recurringTransactions.actions.viewAll')}
                  </Button>
                </div>
              )}
            </CardContent>
          </>
        )}
      </Card>

      {/* Approve Modal */}
      <Dialog open={showApproveModal} onOpenChange={setShowApproveModal}>
        <DialogContent>
          <DialogHeader>
            <DialogTitle className="flex items-center space-x-2">
              <CheckCircle className="w-5 h-5 text-success" />
              <span>{t('recurringTransactions.modal.approveExecution')}</span>
            </DialogTitle>
          </DialogHeader>

          <div className="space-y-4">
            <div className="p-4 bg-success/10 rounded-lg">
              <h3 className="font-medium text-success mb-1">
                {currentExecution?.recurringTransaction?.name}
              </h3>
              <p className="text-sm text-success">
                {t('recurringTransactions.scheduledFor')}: {' '}
                {currentExecution && format(new Date(currentExecution.scheduledDate), 'MMM dd, yyyy')}
              </p>
            </div>

            <div className="space-y-2">
              <label className="text-sm font-medium">
                {t('recurringTransactions.fields.amount')}
              </label>
              <Input
                type="number"
                step="0.01"
                value={approvalData.modifiedAmount || ''}
                onChange={(e) => setApprovalData({
                  ...approvalData,
                  modifiedAmount: parseFloat(e.target.value) || undefined
                })}
                placeholder={t('recurringTransactions.fields.originalAmount')}
              />
            </div>

            <div className="space-y-2">
              <label className="text-sm font-medium">
                {t('recurringTransactions.fields.notes')}
              </label>
              <Textarea
                value={approvalData.notes || ''}
                onChange={(e) => setApprovalData({ ...approvalData, notes: e.target.value })}
                placeholder={t('recurringTransactions.fields.approvalNotes')}
                rows={3}
              />
            </div>

            <div className="flex items-center space-x-2">
              <Checkbox
                checked={approvalData.executeImmediately}
                onCheckedChange={(checked) => setApprovalData({
                  ...approvalData,
                  executeImmediately: checked as boolean
                })}
              />
              <label className="text-sm">
                {t('recurringTransactions.fields.executeImmediately')}
              </label>
            </div>

            <div className="flex justify-end space-x-2">
              <Button
                variant="outline"
                onClick={() => setShowApproveModal(false)}
                disabled={isProcessing}
              >
                {t('common.cancel')}
              </Button>
              <Button
                onClick={handleApprove}
                disabled={isProcessing}
                className="bg-success hover:bg-success/90"
              >
                {isProcessing ? (
                  <LoadingState size="sm" />
                ) : (
                  <>
                    <CheckCircle className="w-4 h-4 mr-1" />
                    {t('recurringTransactions.actions.approve')}
                  </>
                )}
              </Button>
            </div>
          </div>
        </DialogContent>
      </Dialog>

      {/* Reject Modal */}
      <Dialog open={showRejectModal} onOpenChange={setShowRejectModal}>
        <DialogContent>
          <DialogHeader>
            <DialogTitle className="flex items-center space-x-2">
              <XCircle className="w-5 h-5 text-destructive" />
              <span>{t('recurringTransactions.modal.rejectExecution')}</span>
            </DialogTitle>
          </DialogHeader>

          <div className="space-y-4">
            <div className="p-4 bg-destructive/10 rounded-lg">
              <h3 className="font-medium text-destructive mb-1">
                {currentExecution?.recurringTransaction?.name}
              </h3>
              <p className="text-sm text-destructive">
                {t('recurringTransactions.scheduledFor')}: {' '}
                {currentExecution && format(new Date(currentExecution.scheduledDate), 'MMM dd, yyyy')}
              </p>
            </div>

            <div className="space-y-2">
              <label className="text-sm font-medium">
                {t('recurringTransactions.fields.rejectionReason')} *
              </label>
              <Textarea
                value={rejectionData.reason}
                onChange={(e) => setRejectionData({ ...rejectionData, reason: e.target.value })}
                placeholder={t('recurringTransactions.fields.rejectionReasonPlaceholder')}
                rows={3}
              />
            </div>

            <div className="flex items-center space-x-2">
              <Checkbox
                checked={rejectionData.pauseRecurringTransaction}
                onCheckedChange={(checked) => setRejectionData({
                  ...rejectionData,
                  pauseRecurringTransaction: checked as boolean
                })}
              />
              <label className="text-sm">
                {t('recurringTransactions.fields.pauseRecurringTransaction')}
              </label>
            </div>

            <div className="flex justify-end space-x-2">
              <Button
                variant="outline"
                onClick={() => setShowRejectModal(false)}
                disabled={isProcessing}
              >
                {t('common.cancel')}
              </Button>
              <Button
                onClick={handleReject}
                disabled={isProcessing || !rejectionData.reason}
                variant="destructive"
              >
                {isProcessing ? (
                  <LoadingState size="sm" />
                ) : (
                  <>
                    <XCircle className="w-4 h-4 mr-1" />
                    {t('recurringTransactions.actions.reject')}
                  </>
                )}
              </Button>
            </div>
          </div>
        </DialogContent>
      </Dialog>
    </div>
  );
};