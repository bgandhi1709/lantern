import { useLocalSearchParams, useRouter } from 'expo-router';

import { ChaptersScreen } from '../../src/home';

export default function SubjectRoute() {
  const router = useRouter();
  const { childId, subjectId } = useLocalSearchParams<{ childId: string; subjectId: string }>();

  return (
    <ChaptersScreen
      childId={childId}
      subjectId={subjectId}
      onBack={router.back}
      onOpenTab={() => router.push('/coming-next')}
      onAddChild={(board) => router.push({ pathname: '/add-child', params: { board } })}
      onOpenPlan={(planChildId, chapterId) =>
        router.push({
          pathname: '/chapter/[chapterId]/plan',
          params: { chapterId, childId: planChildId, subjectId },
        })
      }
      onOpenHistory={(historyChildId, chapterId) =>
        router.push({
          pathname: '/chapter/[chapterId]/history',
          params: { chapterId, childId: historyChildId },
        })
      }
    />
  );
}
