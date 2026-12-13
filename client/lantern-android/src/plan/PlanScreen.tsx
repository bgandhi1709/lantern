import { useState } from 'react';

import { tapped } from '../shared/analytics';
import { PlanView } from './PlanView';
import { usePlan } from './usePlan';

type Props = {
  childId: string;
  chapterId: string;
  onBack: () => void;
  onOpenConcept: (conceptId: string) => void;
};

export function PlanScreen({ childId, chapterId, onBack, onOpenConcept }: Props) {
  const plan = usePlan(childId, chapterId);
  const [sheetOpen, setSheetOpen] = useState(false);

  return (
    <PlanView
      status={plan.status}
      plan={plan.plan}
      activeChild={plan.activeChild}
      switcherChildren={plan.children}
      sheetOpen={sheetOpen}
      onBack={onBack}
      onOpenConcept={tapped('open-concept', onOpenConcept)}
      onOpenSheet={() => setSheetOpen(true)}
      onCloseSheet={() => setSheetOpen(false)}
      onPickChild={tapped('switch-child', async (id: string) => {
        setSheetOpen(false);
        if (id === childId) return;
        await plan.switchChild(id);
        onBack();
      })}
      onTryAgain={plan.retry}
    />
  );
}
