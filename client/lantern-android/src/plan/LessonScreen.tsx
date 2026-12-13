import { tapped } from '../shared/analytics';
import { LessonView } from './LessonView';
import { useLesson } from './useLesson';

type Props = { childId: string; chapterId: string; conceptId: string; onClose: () => void };

export function LessonScreen({ childId, chapterId, conceptId, onClose }: Props) {
  const lesson = useLesson(childId, chapterId, conceptId);

  return (
    <LessonView
      status={lesson.status}
      concept={lesson.concept}
      conceptNumber={lesson.conceptNumber}
      conceptTotal={lesson.conceptTotal}
      pages={lesson.pages}
      page={lesson.page}
      media={lesson.media}
      hasNextConcept={lesson.hasNextConcept}
      onClose={onClose}
      onBack={lesson.back}
      onNext={lesson.next}
      onNextConcept={tapped('next-concept', lesson.openNextConcept)}
      onTryAgain={lesson.retry}
    />
  );
}
