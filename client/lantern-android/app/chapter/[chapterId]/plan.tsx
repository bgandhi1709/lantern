import { useLocalSearchParams, useRouter } from 'expo-router';

import { PlanScreen } from '../../../src/plan';

export default function PlanRoute() {
  const router = useRouter();
  const { childId, chapterId } = useLocalSearchParams<{ childId: string; chapterId: string }>();

  return (
    <PlanScreen
      childId={childId}
      chapterId={chapterId}
      onBack={router.back}
      onOpenConcept={(conceptId) =>
        router.push({
          pathname: '/chapter/[chapterId]/lesson',
          params: { chapterId, childId, conceptId },
        })
      }
    />
  );
}
