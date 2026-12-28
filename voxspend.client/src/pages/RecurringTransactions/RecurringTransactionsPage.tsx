import { useEffect, useState } from 'react';
import { EmptyState } from "@/components/ui/empty-state";
import { useTranslation } from 'react-i18next';
import { useSearchParams } from 'react-router-dom';
import { AlertCircle, BellRing, Plus, Repeat, RefreshCw } from 'lucide-react';
import MainLayout from '../../components/layout/MainLayout';
import { PageHeader } from '../../components/ui/page-header';
import { Button } from '../../components/ui/button';
import { Card, CardContent } from '../../components/ui/card';
import { LoadingState } from '../../components/ui/loading-state';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '../../components/ui/tabs';
import { RecurringRuleCard } from '../../components/recurring-transactions/RecurringRuleCard';
import { RecurringRuleDialog, type RecurringRuleSubmit } from '../../components/recurring-transactions/RecurringRuleDialog';
import { PendingApprovalList } from '../../components/recurring-transactions/PendingApprovalList';
import { errorMessage } from '../../components/recurring-transactions/recurringFormat';
import { ConfirmDialog } from '../../components/ui/confirm-dialog';
import { useRecurringTransactionStore } from '../../stores/recurringTransactionStore';
import { useToast } from '../../hooks/use-toast';
import { RecurringTransaction, RecurringTransactionExecution, RejectExecutionRequest } from '../../types';

type Tab = 'rules' | 'pending';

const ignore = () => undefined;

const RecurringTransactionsPage = () => {
  const { t } = useTranslation();
  const { toast } = useToast();
  const [searchParams, setSearchParams] = useSearchParams();
  const tab: Tab = searchParams.get('tab') === 'pending' ? 'pending' : 'rules';

  const { rules, pending, isLoading, loadError, load, create, update, remove, pause, resume, approve, reject } =
    useRecurringTransactionStore();

  const [editorOpen, setEditorOpen] = useState(false);
  const [editing, setEditing] = useState<RecurringTransaction | null>(null);
  const [deleting, setDeleting] = useState<RecurringTransaction | null>(null);
  const [busyRuleId, setBusyRuleId] = useState<number | null>(null);
  const [busyExecutionId, setBusyExecutionId] = useState<number | null>(null);

  useEffect(() => {
    load();
  }, [load]);

  const showError = (error: unknown) =>
    toast({ title: t('recurring.errorTitle'), description: errorMessage(error), variant: 'destructive' });

  /** Runs an action on one rule and toasts the result. Rethrows so a dialog can stay open. */
  const runOnRule = async (id: number, action: () => Promise<void>, successKey: string) => {
    setBusyRuleId(id);
    try {
      await action();
      toast({ title: t(successKey) });
    } catch (error) {
      showError(error);
      throw error;
    } finally {
      setBusyRuleId(null);
    }
  };

  const openCreate = () => {
    setEditing(null);
    setEditorOpen(true);
  };

  const openEdit = (rule: RecurringTransaction) => {
    setEditing(rule);
    setEditorOpen(true);
  };

  const handleSubmit = async (request: RecurringRuleSubmit) => {
    try {
      if (request.mode === 'create') {
        await create(request.data);
        toast({ title: t('recurring.toast.created') });
      } else {
        await update(request.id, request.data);
        toast({ title: t('recurring.toast.updated') });
      }
    } catch (error) {
      showError(error);
      throw error;
    }
  };

  const confirmDelete = async () => {
    if (!deleting) return;
    const rule = deleting;
    await runOnRule(rule.id, () => remove(rule.id), 'recurring.toast.deleted').catch(ignore);
  };

  const handleApprove = async (execution: RecurringTransactionExecution) => {
    setBusyExecutionId(execution.id);
    try {
      await approve(execution.id);
      toast({ title: t('recurring.toast.approved') });
    } catch (error) {
      showError(error);
    } finally {
      setBusyExecutionId(null);
    }
  };

  const handleReject = async (execution: RecurringTransactionExecution, rejection: RejectExecutionRequest) => {
    setBusyExecutionId(execution.id);
    try {
      await reject(execution.id, rejection);
      toast({ title: t('recurring.toast.skipped') });
    } catch (error) {
      showError(error);
      throw error;
    } finally {
      setBusyExecutionId(null);
    }
  };

  const renderRules = () => {
    if (rules.length === 0) {
      return (
        <EmptyState
          icon={Repeat}
          title={t('recurring.empty.title')}
          description={t('recurring.empty.description')}
          action={
            <Button className="gap-2" onClick={openCreate}>
              <Plus className="h-4 w-4" aria-hidden />
              {t('recurring.add')}
            </Button>
          }
        />
      );
    }

    return (
      <ul className="grid grid-cols-1 gap-3 lg:grid-cols-2">
        {rules.map((rule) => (
          <li key={rule.id}>
            <RecurringRuleCard
              rule={rule}
              busy={busyRuleId === rule.id}
              onEdit={openEdit}
              onPause={(target) => runOnRule(target.id, () => pause(target.id), 'recurring.toast.paused').catch(ignore)}
              onResume={(target) => runOnRule(target.id, () => resume(target.id), 'recurring.toast.resumed').catch(ignore)}
              onDelete={setDeleting}
            />
          </li>
        ))}
      </ul>
    );
  };

  const renderBody = () => {
    if (isLoading) {
      return <LoadingState message={t('recurring.loading')} />;
    }

    if (loadError) {
      return (
        <Card>
          <CardContent className="flex flex-col items-center px-6 py-12 text-center">
            <AlertCircle className="mb-3 h-10 w-10 text-destructive" aria-hidden />
            <p className="font-medium text-foreground">{t('recurring.loadErrorTitle')}</p>
            <p className="mt-1 max-w-sm text-sm text-muted-foreground">{loadError}</p>
            <Button variant="outline" className="mt-6" onClick={() => load()}>
              <RefreshCw className="mr-1.5 h-4 w-4" />
              {t('recurring.retry')}
            </Button>
          </CardContent>
        </Card>
      );
    }

    return (
      <Tabs
        value={tab}
        onValueChange={(value) => setSearchParams(value === 'pending' ? { tab: 'pending' } : {}, { replace: true })}
      >
        <TabsList className="mb-4 grid w-full grid-cols-[2fr_3fr] sm:inline-flex sm:w-auto">
          <TabsTrigger value="rules">{t('recurring.tabs.rules')}</TabsTrigger>
          <TabsTrigger value="pending" className="gap-1.5">
            {t('recurring.tabs.pending')}
            {pending.length > 0 && (
              <span className="rounded-full bg-destructive px-1.5 text-xs leading-5 text-destructive-foreground">
                {pending.length}
              </span>
            )}
          </TabsTrigger>
        </TabsList>
        <TabsContent value="rules">
          {/* Nothing is recorded until the user approves it, so say so where they land */}
          {pending.length > 0 && (
            <div className="mb-4 flex items-center gap-3 rounded-lg border border-warning-surface/40 bg-warning-surface/15 p-4">
              <BellRing className="h-5 w-5 shrink-0 text-warning" aria-hidden />
              <p className="min-w-0 flex-1 text-sm font-medium text-foreground">
                {t('recurring.waiting', { count: pending.length })}
              </p>
              <Button size="sm" onClick={() => setSearchParams({ tab: 'pending' }, { replace: true })}>
                {t('recurring.review')}
              </Button>
            </div>
          )}
          {renderRules()}
        </TabsContent>
        <TabsContent value="pending">
          <PendingApprovalList
            executions={pending}
            busyId={busyExecutionId}
            onApprove={handleApprove}
            onReject={handleReject}
          />
        </TabsContent>
      </Tabs>
    );
  };

  return (
    <MainLayout>
      <div>
        <PageHeader
          title={t('recurring.title')}
          description={t('recurring.description')}
          actions={
            <Button onClick={openCreate} disabled={isLoading || Boolean(loadError)}>
              <Plus className="mr-1.5 h-4 w-4" />
              {t('recurring.add')}
            </Button>
          }
        />

        {renderBody()}
      </div>

      <RecurringRuleDialog open={editorOpen} rule={editing} onOpenChange={setEditorOpen} onSubmit={handleSubmit} />

      <ConfirmDialog
        open={deleting !== null}
        onOpenChange={(open) => !open && setDeleting(null)}
        title={t('recurring.deleteDialog.title')}
        description={t('recurring.deleteDialog.body', { name: deleting?.name ?? '' })}
        confirmLabel={t('recurring.deleteDialog.confirm')}
        cancelLabel={t('recurring.form.cancel')}
        onConfirm={confirmDelete}
      />
    </MainLayout>
  );
};

export default RecurringTransactionsPage;
