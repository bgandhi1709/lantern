import { useEffect, useRef } from 'react';
import { ScrollView, View } from 'react-native';

import { ConceptVideo } from './ConceptVideo';
import type { ForwardAction } from './lessonActions';
import { LessonFooter } from './LessonFooter';
import { LessonHeader } from './LessonHeader';
import type { LessonPage } from './lessonPages';
import { LessonPageView } from './LessonPageView';
import type { ConceptMedia, PlanConcept } from './planApi';
import { PlanStatusView } from './PlanStatusView';
import { StartPlanCard } from './StartPlanCard';
import type { PlanStatus } from './usePlanRequest';

type Props = {
  status: PlanStatus;
  concept: PlanConcept | null;
  conceptNumber: number;
  conceptTotal: number;
  pages: LessonPage[];
  page: number;
  media: ConceptMedia | null;
  forward: ForwardAction;
  starting: boolean;
  startFailed: boolean;
  onClose: () => void;
  onBack: () => void;
  onNext: () => void;
  onNextConcept: () => void;
  onStart: () => void;
  onTryAgain: () => void;
};

export function LessonView(props: Props) {
  const { concept, pages, page } = props;
  const current = pages[page];
  const scroll = useRef<ScrollView>(null);
  const conceptId = concept?.conceptId;

  useEffect(() => {
    scroll.current?.scrollTo({ y: 0, animated: false });
  }, [conceptId, page]);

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
      <ScrollView ref={scroll} testID="lesson-page" contentContainerClassName="px-5 py-6">
        {concept.hasVideo && props.media ? (
          <View className={current.kind === 'recall' ? 'hidden' : 'mb-5'}>
            <ConceptVideo
              key={concept.conceptId}
              name={concept.name}
              media={props.media}
              paused={current.kind === 'recall'}
            />
          </View>
        ) : null}
        <LessonPageView concept={concept} page={current} />
        {props.forward === 'start' ? <StartPlanCard failed={props.startFailed} /> : null}
      </ScrollView>
      <LessonFooter
        firstPage={page === 0}
        forward={props.forward}
        starting={props.starting}
        onBack={props.onBack}
        onNext={props.onNext}
        onNextConcept={props.onNextConcept}
        onStart={props.onStart}
        onClose={props.onClose}
      />
    </View>
  );
}
