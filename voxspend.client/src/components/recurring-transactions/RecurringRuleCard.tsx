import { useTranslation } from 'react-i18next';
import { MoreVertical, Pause, Pencil, Play, Trash2, ShieldCheck } from 'lucide-react';
import { RecurringTransaction, TransactionType } from '../../types';
import { Card, CardContent } from '../ui/card';
import { Badge } from '../ui/badge';
import { Button } from '../ui/button';
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from '../ui/dropdown-menu';
import { renderIcon } from '../../lib/iconRenderer';
import { formatCurrency } from '../../lib/formatters';
import { cn } from '../../lib/utils';
import { formatScheduleDate, frequencyLabel } from './recurringFormat';

interface RecurringRuleCardProps {
  rule: RecurringTransaction;
  busy: boolean;
  onEdit: (_rule: RecurringTransaction) => void;
  onPause: (_rule: RecurringTransaction) => void;
  onResume: (_rule: RecurringTransaction) => void;
  onDelete: (_rule: RecurringTransaction) => void;
}

export const RecurringRuleCard = ({ rule, busy, onEdit, onPause, onResume, onDelete }: RecurringRuleCardProps) => {
  const { t, i18n } = useTranslation();
  const isIncome = rule.type === TransactionType.Income;
  const isActive = rule.status === 'Active';

  return (
    <Card className={cn(!isActive && 'opacity-80')}>
      <CardContent className="flex items-start gap-3 p-4">
        <div
          className="flex h-10 w-10 shrink-0 items-center justify-center rounded-full text-white"
          style={{ backgroundColor: rule.categoryColor || 'hsl(var(--muted-foreground))' }}
          aria-hidden
        >
          {renderIcon(rule.categoryIcon, rule.type, 'h-5 w-5')}
        </div>

        <div className="min-w-0 flex-1">
          <div className="flex items-start justify-between gap-2">
            <div className="min-w-0">
              <p className="truncate font-medium text-foreground">{rule.name}</p>
              <p className="truncate text-sm text-muted-foreground">
                {frequencyLabel(t, rule.pattern, rule.recurrenceInterval)}
                {rule.accountName ? ` · ${rule.accountName}` : ''}
              </p>
            </div>
            <p
              className={cn(
                'shrink-0 font-semibold tabular-nums',
                isIncome ? 'text-success' : 'text-foreground'
              )}
            >
              {isIncome ? '+' : '−'}
              {formatCurrency(rule.amount, rule.currency)}
            </p>
          </div>

          <div className="mt-2 flex flex-wrap items-center gap-x-3 gap-y-1 text-xs text-muted-foreground">
            <Badge variant={isActive ? 'secondary' : 'outline'}>{t(`recurring.status.${rule.status}`)}</Badge>
            {rule.requiresApproval && (
              <span className="inline-flex items-center gap-1">
                <ShieldCheck className="h-3.5 w-3.5" aria-hidden />
                {t('recurring.needsApproval')}
              </span>
            )}
            <span>
              {rule.nextExecutionDate && rule.status !== 'Completed'
                ? t('recurring.next', {
                    date: formatScheduleDate(rule.nextExecutionDate, rule.timeZoneId, i18n.language),
                  })
                : t('recurring.noNext')}
            </span>
            {rule.executionCount > 0 && <span>{t('recurring.recordedCount', { count: rule.executionCount })}</span>}
          </div>
        </div>

        <DropdownMenu modal={false}>
          <DropdownMenuTrigger asChild>
            <Button variant="ghost" size="icon" className="-mr-2 shrink-0" disabled={busy} aria-label={t('recurring.actions.more')}>
              <MoreVertical className="h-4 w-4" />
            </Button>
          </DropdownMenuTrigger>
          <DropdownMenuContent align="end">
            <DropdownMenuItem onSelect={() => onEdit(rule)}>
              <Pencil className="mr-2 h-4 w-4" />
              {t('recurring.actions.edit')}
            </DropdownMenuItem>
            {rule.status === 'Active' && (
              <DropdownMenuItem onSelect={() => onPause(rule)}>
                <Pause className="mr-2 h-4 w-4" />
                {t('recurring.actions.pause')}
              </DropdownMenuItem>
            )}
            {rule.status === 'Paused' && (
              <DropdownMenuItem onSelect={() => onResume(rule)}>
                <Play className="mr-2 h-4 w-4" />
                {t('recurring.actions.resume')}
              </DropdownMenuItem>
            )}
            <DropdownMenuSeparator />
            <DropdownMenuItem onSelect={() => onDelete(rule)} className="text-destructive focus:text-destructive">
              <Trash2 className="mr-2 h-4 w-4" />
              {t('recurring.actions.delete')}
            </DropdownMenuItem>
          </DropdownMenuContent>
        </DropdownMenu>
      </CardContent>
    </Card>
  );
};
