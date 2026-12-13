import { View } from 'react-native';

import { useStrings } from '../shared/i18n';
import { ConceptVideo } from './ConceptVideo';
import type { ConceptMedia, PlanConcept } from './planApi';
import { PlanSection } from './PlanSection';
import { RecallList } from './RecallList';

type Props = { concept: PlanConcept; media: ConceptMedia | null };

export function ConceptDetails({ concept, media }: Props) {
  const sections = useStrings().plan.sections;

  return (
    <View className="gap-4 px-4 pb-4">
      <PlanSection label={sections.summary} text={concept.summary} />
      {concept.hasVideo && media ? <ConceptVideo name={concept.name} media={media} /> : null}
      <PlanSection label={sections.explain} text={concept.explain} />
      <PlanSection label={sections.howTheBookShowsIt} text={concept.howTheBookShowsIt} />
      <PlanSection label={sections.doItTogether} text={concept.doItTogether} />
      <PlanSection label={sections.watchOut} text={concept.watchOut} />
      <PlanSection label={sections.parentNote} text={concept.parentNote} />
      <PlanSection label={sections.quickCheck} text={concept.quickCheck} />
      <RecallList recall={concept.recall} />
    </View>
  );
}
