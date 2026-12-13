import { useLocalSearchParams, useRouter } from 'expo-router';

import { LessonScreen } from '../../../src/plan';

export default function LessonRoute() {
  const router = useRouter();
  const { childId, chapterId, conceptId } = useLocalSearchParams<{
    childId: string;
    chapterId: string;
    conceptId: string;
  }>();

  return (
    <LessonScreen
      childId={childId}
      chapterId={chapterId}
      conceptId={conceptId}
      onClose={router.back}
    />
  );
}
