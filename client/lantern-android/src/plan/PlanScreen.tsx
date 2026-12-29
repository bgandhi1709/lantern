import { useRef, useState } from 'react';

import { tapped } from '../shared/analytics';
import { PlanView } from './PlanView';
import { usePlan } from './usePlan';
import { usePlanProgress } from './usePlanProgress';

type Props = {
  childId: string;
  chapterId: string;
  onBack: () => void;
  onOpenConcept: (conceptId: string) => void;
};

export function PlanScreen({ childId, chapterId, onBack, onOpenConcept }: Props) {
  const plan = usePlan(childId, chapterId);
  const openFirstConcept = () => {
    const first = plan.plan?.concepts[0];
    if (first) onOpenConcept(first.conceptId);
  };
  const { progress, startStatus, start, isStarting } = usePlanProgress(
    childId,
    chapterId,
    openFirstConcept,
  );
  const [sheetOpen, setSheetOpen] = useState(false);
  const [switchFailed, setSwitchFailed] = useState(false);
  const switching = useRef(false);

  const pickChild = async (id: string) => {
    setSheetOpen(false);
    if (id === childId || switching.current) return;
    switching.current = true;
    setSwitchFailed(false);
    try {
      await plan.switchChild(id);
      onBack();
    } catch {
      setSwitchFailed(true);
    } finally {
      switching.current = false;
    }
  };

  return (
    <PlanView
      status={plan.status}
      plan={plan.plan}
      progress={progress}
      activeChild={plan.activeChild}
      switcherChildren={plan.children}
      sheetOpen={sheetOpen}
      startStatus={startStatus}
      onStart={tapped('start-plan', () => {
        if (plan.plan) start(plan.plan.planId);
      })}
      onContinue={tapped('continue-plan', () => {
        if (progress?.currentConceptId) onOpenConcept(progress.currentConceptId);
      })}
      onBack={() => {
        if (!isStarting()) onBack();
      }}
      onOpenConcept={tapped('open-concept', onOpenConcept)}
      onOpenSheet={() => setSheetOpen(true)}
      onCloseSheet={() => setSheetOpen(false)}
      switchFailed={switchFailed}
      onPickChild={(id: string) => tapped('switch-child', pickChild)(id)}
      onTryAgain={plan.retry}
    />
  );
}
