import { useState, type FormEvent } from 'react';
import { useTranslation } from 'react-i18next';
import { Check, Inbox, SkipForward } from 'lucide-react';
import { RecurringTransactionExecution, RejectExecutionRequest, TransactionType } from '../../types';
import { Card, CardContent } from '../ui/card';
import { Button } from '../ui/button';
import { Input } from '../ui/input';
import { Label } from '../ui/label';
import { Checkbox } from '../ui/checkbox';
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from '../ui/dialog';
import { formatCurrency } from '../../lib/formatters';
import { cn } from '../../lib/utils';
import { formatScheduleDate } from './recurringFormat';

interface PendingApprovalListProps {
  executions: RecurringTransactionExecution[];
  busyId: number | null;
  onApprove: (_execution: RecurringTransactionExecution) => void;
  onReject: (_execution: RecurringTransactionExecution, _data: RejectExecutionRequest) => Promise<void>;
}

export const PendingApprovalList = ({ executions, busyId, onApprove, onReject }: PendingApprovalListProps) => {
  const { t, i18n } = useTranslation();
  const [skipping, setSkipping] = useState<RecurringTransactionExecution | null>(null);
  const [reason, setReason] = useState('');
  const [pauseToo, setPauseToo] = useState(false);
  const [reasonError, setReasonError] = useState(false);

  const openSkip = (execution: RecurringTransactionExecution) => {
    setSkipping(execution);
    setReason('');
    setPauseToo(false);
    setReasonError(false);
  };

  const submitSkip = async (event: FormEvent) => {
    event.preventDefault();
    if (!skipping) return;
    if (!reason.trim()) {
      setReasonError(true);
      return;
    }
    try {
      await onReject(skipping, { reason: reason.trim(), pauseRecurringTransaction: pauseToo });
      setSkipping(null);
    } catch {
      // The caller already showed the error; keep the dialog open.
    }
  };

  if (executions.length === 0) {
    return (
      <Card>
        <CardContent className="flex flex-col items-center px-6 py-12 text-center">
          <Inbox className="mb-3 h-10 w-10 text-muted-foreground" aria-hidden />
          <p className="font-medium text-foreground">{t('recurring.pending.emptyTitle')}</p>
          <p className="mt-1 max-w-sm text-sm text-muted-foreground">{t('recurring.pending.emptyDescription')}</p>
        </CardContent>
      </Card>
    );
  }

  return (
    <>
      <ul className="space-y-3">
        {executions.map((execution) => {
          const rule = execution.recurringTransaction;
          const isIncome = rule?.type === TransactionType.Income;
          const busy = busyId === execution.id;
          return (
            <li key={execution.id}>
              <Card>
                <CardContent className="flex flex-col gap-3 p-4 sm:flex-row sm:items-center">
                  <div className="min-w-0 flex-1">
                    <div className="flex items-start justify-between gap-2">
                      <p className="truncate font-medium text-foreground">{rule?.name}</p>
                      {rule && (
                        <p className={cn('shrink-0 font-semibold tabular-nums', isIncome && 'text-success')}>
                          {isIncome ? '+' : '−'}
                          {formatCurrency(rule.amount, rule.currency)}
                        </p>
                      )}
                    </div>
                    <p className="text-sm text-muted-foreground">
                      {t('recurring.pending.due', {
                        date: formatScheduleDate(execution.scheduledDate, rule?.timeZoneId ?? 'UTC', i18n.language),
                      })}
                      {rule?.accountName ? ` · ${rule.accountName}` : ''}
                    </p>
                  </div>
                  <div className="flex gap-2 sm:shrink-0">
                    <Button
                      variant="outline"
                      size="sm"
                      className="flex-1 sm:flex-none"
                      disabled={busy}
                      onClick={() => openSkip(execution)}
                    >
                      <SkipForward className="mr-1.5 h-4 w-4" />
                      {t('recurring.pending.skip')}
                    </Button>
                    <Button size="sm" className="flex-1 sm:flex-none" disabled={busy} onClick={() => onApprove(execution)}>
                      <Check className="mr-1.5 h-4 w-4" />
                      {t('recurring.pending.approve')}
                    </Button>
                  </div>
                </CardContent>
              </Card>
            </li>
          );
        })}
      </ul>

      <Dialog open={skipping !== null} onOpenChange={(open) => !open && setSkipping(null)}>
        <DialogContent className="sm:max-w-md">
          <DialogHeader>
            <DialogTitle>{t('recurring.pending.skipTitle')}</DialogTitle>
          </DialogHeader>
          <form onSubmit={submitSkip} className="space-y-4" noValidate>
            <div className="space-y-2">
              <Label htmlFor="skip-reason">{t('recurring.pending.reason')}</Label>
              <Input
                id="skip-reason"
                value={reason}
                maxLength={500}
                placeholder={t('recurring.pending.reasonPlaceholder')}
                onChange={(event) => setReason(event.target.value)}
                aria-invalid={reasonError}
              />
              {reasonError && <p className="text-sm text-destructive">{t('recurring.pending.reasonRequired')}</p>}
            </div>
            <div className="flex items-center gap-2">
              <Checkbox id="skip-pause" checked={pauseToo} onCheckedChange={(checked) => setPauseToo(checked === true)} />
              <Label htmlFor="skip-pause">{t('recurring.pending.pauseToo')}</Label>
            </div>
            <DialogFooter className="gap-2 sm:gap-0">
              <Button type="button" variant="outline" onClick={() => setSkipping(null)}>
                {t('recurring.form.cancel')}
              </Button>
              <Button type="submit" disabled={skipping !== null && busyId === skipping.id}>
                {t('recurring.pending.skip')}
              </Button>
            </DialogFooter>
          </form>
        </DialogContent>
      </Dialog>
    </>
  );
};
