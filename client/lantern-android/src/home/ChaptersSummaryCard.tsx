import { Text, View } from 'react-native';

import { useStrings } from '../shared/i18n';
import { ConceptBar } from '../shared/ui/ConceptBar';
import type { SubjectProgress } from './chaptersApi';

type Props = { subjectName: string; childName: string; progress: SubjectProgress };

export function ChaptersSummaryCard({ subjectName, childName, progress }: Props) {
  const text = useStrings().home.chapters;

  return (
    <View className="gap-2.5 lantern-card px-4 py-3.5">
      <View className="flex-row items-baseline justify-between gap-2">
        <Text accessibilityRole="header" className="shrink lantern-item-title">
          {text.summaryTitle(subjectName, childName)}
        </Text>
        <Text className="lantern-chapter-meta">
          {text.completeOf(progress.chaptersComplete, progress.chapterCount)}
        </Text>
      </View>
      {progress.conceptCount > 0 ? (
        <>
          <ConceptBar checked={progress.conceptsChecked} total={progress.conceptCount} />
          <Text className="lantern-footnote">{text.countedInConcepts}</Text>
        </>
      ) : null}
    </View>
  );
}
