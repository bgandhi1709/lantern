import { FlatList, Text, View } from 'react-native';

import { ChildPill, ChildSheet } from '../home';
import type { HomeChild } from '../home';
import { useStrings } from '../shared/i18n';
import { ErrorText } from '../shared/ui/ErrorText';
import { TopBar } from '../shared/ui/TopBar';
import { ConceptRow } from './ConceptRow';
import { PlanChapterCard } from './PlanChapterCard';
import type { ChapterPlan } from './planApi';
import { PlanStatusView } from './PlanStatusView';
import { StartFooter } from './StartFooter';
import type { PlanStatus } from './usePlanRequest';
import type { StartStatus } from './usePlanStart';

type Props = {
  status: PlanStatus;
  plan: ChapterPlan | null;
  activeChild: HomeChild | null;
  switcherChildren: HomeChild[];
  sheetOpen: boolean;
  switchFailed: boolean;
  startStatus: StartStatus;
  onStart: () => void;
  onContinue: () => void;
  onBack: () => void;
  onOpenConcept: (conceptId: string) => void;
  onOpenSheet: () => void;
  onCloseSheet: () => void;
  onPickChild: (childId: string) => void;
  onTryAgain: () => void;
};

export function PlanView(props: Props) {
  const { plan, activeChild } = props;
  const text = useStrings().plan;

  return (
    <View className="flex-1 bg-ground pt-safe">
      <TopBar title={text.title} onBack={props.onBack}>
        {activeChild ? <ChildPill name={activeChild.name} onPress={props.onOpenSheet} /> : null}
      </TopBar>
      {props.switchFailed ? <ErrorText className="px-4 pb-2">{text.switchFailed}</ErrorText> : null}
      <FlatList
        testID="plan-list"
        data={props.status === 'ready' && plan ? plan.concepts : []}
        keyExtractor={(concept) => concept.conceptId}
        renderItem={({ item }) => (
          <ConceptRow concept={item} onOpen={() => props.onOpenConcept(item.conceptId)} />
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
        ListEmptyComponent={<PlanStatusView status={props.status} onTryAgain={props.onTryAgain} />}
        contentContainerClassName="px-4 pb-safe pt-1"
      />
      {props.status === 'ready' && plan && props.startStatus !== 'unknown' ? (
        <StartFooter
          status={props.startStatus}
          onStart={props.onStart}
          onContinue={props.onContinue}
        />
      ) : null}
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
