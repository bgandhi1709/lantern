import { Text, View } from 'react-native';

import { useStrings } from '../shared/i18n';
import { ConceptBar } from '../shared/ui/ConceptBar';
import type { ChapterPlan, PlanProgress } from './planApi';

type Props = { plan: ChapterPlan; progress: PlanProgress | null };

export function PlanChapterCard({ plan, progress }: Props) {
  const text = useStrings().plan;

  return (
    <View className="gap-2 rounded-card border border-line bg-tile p-4">
      <Text className="lantern-chapter-meta">
        {text.subjectClass(plan.subjectName, plan.classLevel)}
      </Text>
      <Text accessibilityRole="header" className="lantern-screen-title">
        {plan.title}
      </Text>
      <Text className="lantern-paragraph">{plan.summary}</Text>
      {progress ? (
        <ConceptBar checked={progress.chapter.conceptsChecked} total={plan.concepts.length} />
      ) : (
        <View className="self-start lantern-chip px-3 py-1">
          <Text className="lantern-chapter-meta">{text.conceptCount(plan.concepts.length)}</Text>
        </View>
      )}
    </View>
  );
}
