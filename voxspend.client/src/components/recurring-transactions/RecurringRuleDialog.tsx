import { useEffect, useMemo, useState, type FormEvent } from 'react';
import { useTranslation } from 'react-i18next';
import { ChevronDown, X } from 'lucide-react';
import {
  CreateRecurringTransactionRequest,
  RECURRENCE_PATTERNS,
  RecurrencePattern,
  RecurringTransaction,
  TransactionType,
  UpdateRecurringTransactionRequest,
} from '../../types';
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from '../ui/dialog';
import { Button } from '../ui/button';
import { Input } from '../ui/input';
import { Label } from '../ui/label';
import { Textarea } from '../ui/textarea';
import { Checkbox } from '../ui/checkbox';
import { DatePicker } from '../ui/date-picker';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '../ui/select';
import { AccountSelect } from '../accounts/AccountSelect';
import CategorySelectModal from '../categories/CategorySelectModal';
import { useAccountStore } from '../../stores/accountStore';
import { useCategoryStore } from '../../stores/categoryStore';
import { renderIcon } from '../../lib/iconRenderer';
import { cn } from '../../lib/utils';
import { categoryDisplayName } from '../../lib/categoryName';
import {
  browserTimeZone,
  dayInZone,
  formatScheduleDate,
  toLocalMidnightIso,
} from './recurringFormat';

export type RecurringRuleSubmit =
  | { mode: 'create'; data: CreateRecurringTransactionRequest }
  | { mode: 'edit'; id: number; data: UpdateRecurringTransactionRequest };

interface RecurringRuleDialogProps {
  open: boolean;
  /** The rule to edit; omit to create a new one. */
  rule?: RecurringTransaction | null;
  onOpenChange: (_open: boolean) => void;
  /** Saves the rule; rejects with the server message on failure. */
  onSubmit: (_request: RecurringRuleSubmit) => Promise<void>;
}

interface FormState {
  name: string;
  type: TransactionType;
  amount: string;
  accountId: number;
  categoryId: number;
  pattern: RecurrencePattern;
  interval: string;
  startDate: Date;
  endDate: Date | null;
  requiresApproval: boolean;
  notes: string;
}

type FieldErrors = Partial<Record<'name' | 'amount' | 'accountId' | 'categoryId' | 'endDate', string>>;

const today = () => {
  const now = new Date();
  return new Date(now.getFullYear(), now.getMonth(), now.getDate());
};

const initialState = (rule: RecurringTransaction | null | undefined): FormState =>
  rule
    ? {
        name: rule.name,
        type: rule.type,
        amount: String(rule.amount),
        accountId: rule.accountId,
        categoryId: rule.categoryId,
        pattern: rule.pattern,
        interval: String(rule.recurrenceInterval),
        startDate: dayInZone(rule.startDate, rule.timeZoneId),
        endDate: rule.endDate ? dayInZone(rule.endDate, rule.timeZoneId) : null,
        requiresApproval: rule.requiresApproval,
        notes: rule.notes ?? '',
      }
    : {
        name: '',
        type: TransactionType.Expense,
        amount: '',
        accountId: 0,
        categoryId: 0,
        pattern: 'Monthly',
        interval: '1',
        startDate: today(),
        endDate: null,
        requiresApproval: false,
        notes: '',
      };

export const RecurringRuleDialog = ({ open, rule, onOpenChange, onSubmit }: RecurringRuleDialogProps) => {
  const { t, i18n } = useTranslation();
  const { accounts, defaultAccount, fetchDefaultAccount } = useAccountStore();
  const { categories, fetchCategories } = useCategoryStore();
  const isEdit = Boolean(rule);
  const timeZone = useMemo(browserTimeZone, []);

  const [form, setForm] = useState<FormState>(() => initialState(rule));
  const [errors, setErrors] = useState<FieldErrors>({});
  const [saving, setSaving] = useState(false);
  const [categoryPickerOpen, setCategoryPickerOpen] = useState(false);
  // Bumped to remount the end-date picker when it is cleared (the picker keeps its own state).
  const [endPickerKey, setEndPickerKey] = useState(0);

  useEffect(() => {
    if (!open) return;
    setForm(initialState(rule));
    setErrors({});
    fetchCategories();
    if (!rule) fetchDefaultAccount();
  }, [open, rule, fetchCategories, fetchDefaultAccount]);

  // New rules start on the default account.
  useEffect(() => {
    if (open && !rule && defaultAccount) {
      setForm((current) => (current.accountId ? current : { ...current, accountId: defaultAccount.id }));
    }
  }, [open, rule, defaultAccount]);

  const set = <K extends keyof FormState>(key: K, value: FormState[K]) =>
    setForm((current) => ({ ...current, [key]: value }));

  const setType = (type: TransactionType) =>
    setForm((current) => {
      if (current.type === type) return current;
      // A category belongs to one type; clear it when switching.
      return { ...current, type, categoryId: 0 };
    });

  const selectedCategory = categories.find((category) => category.id === form.categoryId);

  const validate = (): FieldErrors => {
    const next: FieldErrors = {};
    const amount = Number(form.amount);
    if (!form.name.trim()) next.name = t('recurring.validation.nameRequired');
    if (!Number.isFinite(amount) || amount <= 0) next.amount = t('recurring.validation.amountInvalid');
    if (!form.accountId) next.accountId = t('recurring.validation.accountRequired');
    if (!form.categoryId) next.categoryId = t('recurring.validation.categoryRequired');
    if (form.endDate && form.endDate < form.startDate) next.endDate = t('recurring.validation.endBeforeStart');
    return next;
  };

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    const found = validate();
    setErrors(found);
    if (Object.keys(found).length > 0) return;

    const account = accounts.find((candidate) => candidate.id === form.accountId);
    const ruleFields = {
      name: form.name.trim(),
      amount: Number(form.amount),
      currency: (account?.currency ?? rule?.currency ?? 'USD') as CreateRecurringTransactionRequest['currency'],
      type: form.type,
      categoryId: form.categoryId,
      accountId: form.accountId,
      pattern: form.pattern,
      recurrenceInterval: Math.min(365, Math.max(1, Math.trunc(Number(form.interval)) || 1)),
      endDate: form.endDate ? toLocalMidnightIso(form.endDate) : null,
      timeZoneId: timeZone,
      requiresApproval: form.requiresApproval,
      notes: form.notes.trim() || undefined,
    };

    setSaving(true);
    try {
      if (rule) {
        await onSubmit({ mode: 'edit', id: rule.id, data: ruleFields });
      } else {
        await onSubmit({
          mode: 'create',
          data: { ...ruleFields, startDate: toLocalMidnightIso(form.startDate), isEnabled: true },
        });
      }
      onOpenChange(false);
    } catch {
      // The caller already showed the error; keep the dialog open so nothing typed is lost.
    } finally {
      setSaving(false);
    }
  };

  const fieldError = (key: keyof FieldErrors) =>
    errors[key] ? <p className="text-sm text-destructive">{errors[key]}</p> : null;

  return (
    <>
      <Dialog open={open} onOpenChange={(next) => !saving && onOpenChange(next)}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader>
            <DialogTitle>{isEdit ? t('recurring.form.editTitle') : t('recurring.form.createTitle')}</DialogTitle>
          </DialogHeader>

          <form onSubmit={handleSubmit} className="space-y-4" noValidate>
            <div className="space-y-2">
              <Label htmlFor="recurring-name">{t('recurring.form.name')}</Label>
              <Input
                id="recurring-name"
                value={form.name}
                maxLength={200}
                placeholder={t('recurring.form.namePlaceholder')}
                onChange={(event) => set('name', event.target.value)}
                aria-invalid={Boolean(errors.name)}
              />
              {fieldError('name')}
            </div>

            <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
              <div className="space-y-2">
                <Label id="recurring-type-label">{t('recurring.form.type')}</Label>
                <div
                  className="grid grid-cols-2 gap-1 rounded-md border border-input p-1"
                  role="radiogroup"
                  aria-labelledby="recurring-type-label"
                >
                  {[TransactionType.Expense, TransactionType.Income].map((type) => (
                    <button
                      key={type}
                      type="button"
                      role="radio"
                      aria-checked={form.type === type}
                      onClick={() => setType(type)}
                      className={cn(
                        'rounded px-3 py-1.5 text-sm transition-colors',
                        form.type === type
                          ? 'bg-primary text-primary-foreground'
                          : 'text-muted-foreground hover:bg-muted'
                      )}
                    >
                      {type === TransactionType.Expense ? t('recurring.form.expense') : t('recurring.form.income')}
                    </button>
                  ))}
                </div>
              </div>

              <div className="space-y-2">
                <Label htmlFor="recurring-amount">{t('recurring.form.amount')}</Label>
                <Input
                  id="recurring-amount"
                  type="number"
                  inputMode="decimal"
                  min="0.01"
                  step="0.01"
                  value={form.amount}
                  onChange={(event) => set('amount', event.target.value)}
                  aria-invalid={Boolean(errors.amount)}
                />
                {fieldError('amount')}
              </div>
            </div>

            <div className="space-y-2">
              <Label htmlFor="recurring-account">{t('recurring.form.account')}</Label>
              <AccountSelect
                id="recurring-account"
                value={form.accountId ? String(form.accountId) : ''}
                onValueChange={(value) => set('accountId', Number(value))}
                placeholder={t('recurring.form.selectAccount')}
                showBalance={false}
              />
              {fieldError('accountId')}
            </div>

            <div className="space-y-2">
              <Label id="recurring-category-label">{t('recurring.form.category')}</Label>
              <button
                id="recurring-category"
                type="button"
                aria-labelledby="recurring-category-label recurring-category"
                onClick={() => setCategoryPickerOpen(true)}
                className={cn(
                  'flex h-10 w-full items-center gap-2 rounded-md border border-input bg-background px-3 text-left text-sm hover:bg-muted/50',
                  errors.categoryId && 'border-destructive'
                )}
              >
                {selectedCategory ? (
                  <>
                    <span
                      className="flex h-5 w-5 items-center justify-center rounded-full text-white"
                      style={{ backgroundColor: selectedCategory.color || 'hsl(var(--muted-foreground))' }}
                      aria-hidden
                    >
                      {renderIcon(selectedCategory.icon, selectedCategory.type, 'h-3 w-3')}
                    </span>
                    <span className="truncate text-foreground">{categoryDisplayName(t, selectedCategory.name)}</span>
                  </>
                ) : (
                  <span className="text-muted-foreground">{t('recurring.form.selectCategory')}</span>
                )}
                <ChevronDown className="ml-auto h-4 w-4 shrink-0 opacity-50" aria-hidden />
              </button>
              {fieldError('categoryId')}
            </div>

            <div className="grid grid-cols-[minmax(0,1fr)_minmax(0,1.3fr)] gap-4">
              <div className="space-y-2">
                <Label htmlFor="recurring-frequency">{t('recurring.form.frequency')}</Label>
                <Select value={form.pattern} onValueChange={(value) => set('pattern', value as RecurrencePattern)}>
                  <SelectTrigger id="recurring-frequency">
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent>
                    {RECURRENCE_PATTERNS.map((pattern) => (
                      <SelectItem key={pattern} value={pattern}>
                        {t(`recurring.pattern.${pattern}`)}
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>
              </div>
              <div className="space-y-2">
                <Label htmlFor="recurring-interval">{t('recurring.form.interval')}</Label>
                {/* Reads as a sentence: "Every [1] month" */}
                <div className="flex items-center gap-2 text-sm text-foreground">
                  <span className="shrink-0" aria-hidden>{t('recurring.form.every')}</span>
                  <Input
                    id="recurring-interval"
                    type="number"
                    inputMode="numeric"
                    min="1"
                    max="365"
                    className="min-w-0 px-2 text-center"
                    value={form.interval}
                    onChange={(event) => set('interval', event.target.value)}
                    aria-label={`${t('recurring.form.interval')} (${t(`recurring.unit.${form.pattern}`)})`}
                  />
                  <span className="shrink-0" aria-hidden>
                    {t(`recurring.${Number(form.interval) === 1 ? 'unitOne' : 'unit'}.${form.pattern}`)}
                  </span>
                </div>
              </div>
            </div>

            <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
              <div className="space-y-2">
                <Label id="recurring-start-label">{t('recurring.form.startDate')}</Label>
                {isEdit && rule ? (
                  <>
                    <p className="flex h-10 items-center rounded-md border border-input bg-muted/40 px-3 text-sm">
                      {formatScheduleDate(rule.startDate, rule.timeZoneId, i18n.language)}
                    </p>
                    <p className="text-xs text-muted-foreground">{t('recurring.form.startDateLocked')}</p>
                  </>
                ) : (
                  <>
                    <DatePicker
                      id="recurring-start"
                      aria-labelledby="recurring-start-label recurring-start"
                      date={form.startDate}
                      onSelect={(date) => set('startDate', date)}
                    />
                    <p className="text-xs text-muted-foreground">{t('recurring.form.startDateHint')}</p>
                  </>
                )}
              </div>

              <div className="space-y-2">
                <Label id="recurring-end-label">{t('recurring.form.endDate')}</Label>
                <div className="flex items-center gap-1">
                  <div className="min-w-0 flex-1">
                    <DatePicker
                      key={endPickerKey}
                      id="recurring-end"
                      aria-labelledby="recurring-end-label recurring-end"
                      date={form.endDate ?? undefined}
                      onSelect={(date) => set('endDate', date)}
                    />
                  </div>
                  {form.endDate && (
                    <Button
                      type="button"
                      variant="ghost"
                      size="icon"
                      aria-label={t('recurring.form.clearEndDate')}
                      onClick={() => {
                        set('endDate', null);
                        setEndPickerKey((key) => key + 1);
                      }}
                    >
                      <X className="h-4 w-4" />
                    </Button>
                  )}
                </div>
                {!form.endDate && <p className="text-xs text-muted-foreground">{t('recurring.form.noEndDate')}</p>}
                {fieldError('endDate')}
              </div>
            </div>

            <div className="flex items-start gap-3 rounded-md bg-muted/50 p-3">
              <Checkbox
                id="recurring-approval"
                checked={form.requiresApproval}
                onCheckedChange={(checked) => set('requiresApproval', checked === true)}
                className="mt-0.5"
              />
              <div className="space-y-1">
                <Label htmlFor="recurring-approval">{t('recurring.form.requiresApproval')}</Label>
                <p className="text-xs text-muted-foreground">{t('recurring.form.requiresApprovalHint')}</p>
              </div>
            </div>

            <div className="space-y-2">
              <Label htmlFor="recurring-notes">{t('recurring.form.notes')}</Label>
              <Textarea
                id="recurring-notes"
                rows={2}
                maxLength={500}
                value={form.notes}
                onChange={(event) => set('notes', event.target.value)}
              />
            </div>

            {/* Saving moves a rule to this device's time zone: say so when that is a change */}
            {rule && rule.timeZoneId !== timeZone && (
              <p className="text-xs text-muted-foreground">{t('recurring.form.timeZone', { zone: timeZone })}</p>
            )}

            <DialogFooter>
              <Button type="button" variant="outline" disabled={saving} onClick={() => onOpenChange(false)}>
                {t('recurring.form.cancel')}
              </Button>
              <Button type="submit" disabled={saving}>
                {saving ? t('recurring.form.saving') : t('recurring.form.save')}
              </Button>
            </DialogFooter>
          </form>
        </DialogContent>
      </Dialog>

      <CategorySelectModal
        isOpen={categoryPickerOpen}
        onClose={() => setCategoryPickerOpen(false)}
        selectedCategoryIds={form.categoryId ? [form.categoryId] : []}
        onCategoriesSelected={(ids) => {
          if (ids.length > 0) set('categoryId', ids[0]);
        }}
        title={t('recurring.form.selectCategory')}
        multiple={false}
        restrictToType={form.type}
      />
    </>
  );
};
