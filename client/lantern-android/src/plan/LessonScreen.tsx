import { tapped } from '../shared/analytics';
import { LessonView } from './LessonView';
import { useLesson } from './useLesson';

type Props = { childId: string; chapterId: string; conceptId: string; onClose: () => void };

export function LessonScreen({ childId, chapterId, conceptId, onClose }: Props) {
  const lesson = useLesson(childId, chapterId, conceptId);
  const close = () => {
    if (!lesson.progress.isStarting()) onClose();
  };

  return (
    <LessonView
      status={lesson.status}
      concept={lesson.concept}
      conceptNumber={lesson.conceptNumber}
      conceptTotal={lesson.conceptTotal}
      pages={lesson.pages}
      page={lesson.page}
      media={lesson.media}
      forward={lesson.forward}
      starting={lesson.progress.starting}
      startFailed={lesson.progress.startFailed}
      onClose={close}
      onBack={lesson.back}
      onNext={lesson.next}
      onNextConcept={tapped('next-concept', lesson.openNextConcept)}
      onStart={tapped('start-plan-from-lesson', lesson.start)}
      onTryAgain={lesson.retry}
    />
  );
}
