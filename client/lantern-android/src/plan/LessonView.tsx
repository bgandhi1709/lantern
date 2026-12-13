import { ScrollView, View } from 'react-native';

import { LessonFooter } from './LessonFooter';
import { LessonHeader } from './LessonHeader';
import type { LessonPage } from './lessonPages';
import { LessonPageView } from './LessonPageView';
import type { ConceptMedia, PlanConcept } from './planApi';
import { PlanStatusView } from './PlanStatusView';
import type { PlanStatus } from './usePlanRequest';

type Props = {
  status: PlanStatus;
  concept: PlanConcept | null;
  conceptNumber: number;
  conceptTotal: number;
  pages: LessonPage[];
  page: number;
  media: ConceptMedia | null;
  hasNextConcept: boolean;
  onClose: () => void;
  onBack: () => void;
  onNext: () => void;
  onNextConcept: () => void;
  onTryAgain: () => void;
};

export function LessonView(props: Props) {
  const { concept, pages, page } = props;
  const current = pages[page];

  if (props.status !== 'ready' || !concept || !current) {
    return (
      <View className="flex-1 bg-ground px-4 pt-safe">
        <PlanStatusView status={props.status} onTryAgain={props.onTryAgain} />
      </View>
    );
  }

  return (
    <View className="flex-1 bg-ground pt-safe">
      <LessonHeader
        name={concept.name}
        conceptNumber={props.conceptNumber}
        conceptTotal={props.conceptTotal}
        page={page}
        pageTotal={pages.length}
        onClose={props.onClose}
      />
      <ScrollView
        key={`${concept.conceptId}/${page}`}
        testID="lesson-page"
        contentContainerClassName="px-5 py-6"
      >
        <LessonPageView concept={concept} page={current} media={props.media} />
      </ScrollView>
      <LessonFooter
        firstPage={page === 0}
        lastPage={page === pages.length - 1}
        hasNextConcept={props.hasNextConcept}
        onBack={props.onBack}
        onNext={props.onNext}
        onNextConcept={props.onNextConcept}
        onClose={props.onClose}
      />
    </View>
  );
}
