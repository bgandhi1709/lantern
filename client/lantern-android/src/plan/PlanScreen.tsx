import { useState } from 'react';

import { tapped } from '../shared/analytics';
import { PlanView } from './PlanView';
import { usePlan } from './usePlan';

type Props = { childId: string; chapterId: string; onBack: () => void };

export function PlanScreen({ childId, chapterId, onBack }: Props) {
  const plan = usePlan(childId, chapterId);
  const [sheetOpen, setSheetOpen] = useState(false);

  return (
    <PlanView
      status={plan.status}
      plan={plan.plan}
      openConceptId={plan.openConceptId}
      media={plan.media}
      activeChild={plan.activeChild}
      switcherChildren={plan.children}
      sheetOpen={sheetOpen}
      onBack={onBack}
      onToggleConcept={tapped('open-concept', plan.toggleConcept)}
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
