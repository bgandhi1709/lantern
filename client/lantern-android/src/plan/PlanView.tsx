import { ActivityIndicator, FlatList, Text, View } from 'react-native';

import { ChildPill, ChildSheet } from '../home';
import type { HomeChild } from '../home';
import { useStrings } from '../shared/i18n';
import { useColors } from '../shared/theme';
import { PrimaryButton } from '../shared/ui/PrimaryButton';
import { TopBar } from '../shared/ui/TopBar';
import { ConceptRow } from './ConceptRow';
import { PlanChapterCard } from './PlanChapterCard';
import type { ChapterPlan, ConceptMedia } from './planApi';
import type { PlanStatus } from './usePlan';

type Props = {
  status: PlanStatus;
  plan: ChapterPlan | null;
  openConceptId: string | null;
  media: ConceptMedia | null;
  activeChild: HomeChild | null;
  switcherChildren: HomeChild[];
  sheetOpen: boolean;
  onBack: () => void;
  onToggleConcept: (conceptId: string) => void;
  onOpenSheet: () => void;
  onCloseSheet: () => void;
  onPickChild: (childId: string) => void;
  onTryAgain: () => void;
};

export function PlanView(props: Props) {
  const { plan, activeChild } = props;
  const strings = useStrings();
  const text = strings.plan;
  const colors = useColors();

  const empty =
    props.status === 'loading' ? (
      <View
        accessible
        accessibilityLiveRegion="polite"
        accessibilityLabel={text.loading}
        className="flex-row items-center gap-3 py-4"
      >
        <ActivityIndicator color={colors.accent} />
        <Text className="shrink lantern-hint">{text.loading}</Text>
      </View>
    ) : props.status === 'no-plan' ? (
      <Text className="lantern-card-padded lantern-intro-text">{text.noPlan}</Text>
    ) : props.status === 'failed' ? (
      <View className="items-start gap-3 py-2">
        <Text accessibilityLiveRegion="polite" className="lantern-error-message">
          {text.failed}
        </Text>
        <PrimaryButton label={strings.home.tryAgain} onPress={props.onTryAgain} />
      </View>
    ) : null;

  return (
    <View className="flex-1 bg-ground pt-safe">
      <TopBar title={text.title} onBack={props.onBack}>
        {activeChild ? <ChildPill name={activeChild.name} onPress={props.onOpenSheet} /> : null}
      </TopBar>
      <FlatList
        testID="plan-list"
        data={props.status === 'ready' && plan ? plan.concepts : []}
        keyExtractor={(concept) => concept.conceptId}
        renderItem={({ item }) => (
          <ConceptRow
            concept={item}
            open={item.conceptId === props.openConceptId}
            media={item.conceptId === props.openConceptId ? props.media : null}
            onToggle={() => props.onToggleConcept(item.conceptId)}
          />
        )}
        ItemSeparatorComponent={() => <View className="h-2" />}
        ListHeaderComponent={
          props.status === 'ready' && plan ? (
            <View className="gap-4 pb-3">
              <PlanChapterCard plan={plan} />
              <Text accessibilityRole="header" className="lantern-label">
                {text.inBookOrder}
              </Text>
            </View>
          ) : null
        }
        ListEmptyComponent={empty}
        contentContainerClassName="px-4 pb-safe pt-1"
      />
      {activeChild ? (
        <ChildSheet
          visible={props.sheetOpen}
          switcherChildren={props.switcherChildren}
          activeId={activeChild.id}
          onPick={props.onPickChild}
          onClose={props.onCloseSheet}
        />
      ) : null}
    </View>
  );
}
