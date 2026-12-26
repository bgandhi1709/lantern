import { View } from 'react-native';

import { useStrings } from '../shared/i18n';
import { OutlineButton } from '../shared/ui/OutlineButton';
import { PrimaryButton } from '../shared/ui/PrimaryButton';
import type { ForwardAction } from './lessonActions';

type Props = {
  firstPage: boolean;
  forward: ForwardAction;
  starting: boolean;
  onBack: () => void;
  onNext: () => void;
  onNextConcept: () => void;
  onStart: () => void;
  onClose: () => void;
};

export function LessonFooter(props: Props) {
  const text = useStrings().plan.lesson;
  const forward: Record<ForwardAction, { label: string; onPress: () => void }> = {
    next: { label: text.next, onPress: props.onNext },
    'next-concept': { label: text.nextConcept, onPress: props.onNextConcept },
    'back-to-plan': { label: text.backToPlan, onPress: props.onClose },
    start: { label: props.starting ? text.starting : text.startThisPlan, onPress: props.onStart },
  };
  const { label, onPress } = forward[props.forward];

  return (
    <View className="flex-row gap-2.5 border-t border-line px-4 pb-safe pt-3">
      {props.firstPage ? null : (
        <View className="flex-1">
          <OutlineButton label={text.back} onPress={props.onBack} />
        </View>
      )}
      <View className="flex-[2]">
        <PrimaryButton label={label} disabled={props.starting} onPress={onPress} />
      </View>
    </View>
  );
}
