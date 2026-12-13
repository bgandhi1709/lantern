import { useLocalSearchParams, useRouter } from 'expo-router';

import { PlanScreen } from '../../../src/plan';

export default function PlanRoute() {
  const router = useRouter();
  const { childId, chapterId } = useLocalSearchParams<{ childId: string; chapterId: string }>();

  return <PlanScreen childId={childId} chapterId={chapterId} onBack={router.back} />;
}
