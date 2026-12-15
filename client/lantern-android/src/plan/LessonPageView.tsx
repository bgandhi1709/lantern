import { Text, View } from 'react-native';

import { useStrings } from '../shared/i18n';
import { ConceptVideo } from './ConceptVideo';
import type { LessonPage } from './lessonPages';
import type { ConceptMedia, PlanConcept } from './planApi';
import { PlanSection } from './PlanSection';
import { ReadableParagraphs } from './ReadableParagraphs';
import { RecallList } from './RecallList';

type Props = { concept: PlanConcept; page: LessonPage; media: ConceptMedia | null };

export function LessonPageView({ concept, page, media }: Props) {
  const text = useStrings().plan;

  if (page.kind === 'recall') return <RecallList recall={concept.recall} />;

  if (page.kind === 'step') {
    return (
      <View className="gap-4">
        {concept.hasVideo && media ? <ConceptVideo name={concept.name} media={media} /> : null}
        <View className="flex-row items-center gap-2.5">
          <View className="size-10 items-center justify-center rounded-control bg-tile">
            <Text className="lantern-chapter-meta">{page.number}</Text>
          </View>
          <Text accessibilityRole="header" className="lantern-chapter-meta">
            {text.lesson.step(page.number)} · {text.sections[page.step]}
          </Text>
        </View>
        <ReadableParagraphs text={page.text} />
      </View>
    );
  }

  return (
    <View className="gap-5">
      {concept.hasVideo && media ? <ConceptVideo name={concept.name} media={media} /> : null}
      <Text accessibilityRole="header" className="lantern-chapter-meta">
        {text.lesson.beforeYouStart}
      </Text>
      <ReadableParagraphs text={concept.summary} />
      <PlanSection label={text.sections.parentNote} text={concept.parentNote} />
      <PlanSection label={text.sections.watchOut} text={concept.watchOut} />
    </View>
  );
}
