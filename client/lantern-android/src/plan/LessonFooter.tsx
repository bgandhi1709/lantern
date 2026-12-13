import { View } from 'react-native';

import { useStrings } from '../shared/i18n';
import { OutlineButton } from '../shared/ui/OutlineButton';
import { PrimaryButton } from '../shared/ui/PrimaryButton';

type Props = {
  firstPage: boolean;
  lastPage: boolean;
  hasNextConcept: boolean;
  onBack: () => void;
  onNext: () => void;
  onNextConcept: () => void;
  onClose: () => void;
};

export function LessonFooter(props: Props) {
  const text = useStrings().plan.lesson;
  const forward = !props.lastPage
    ? { label: text.next, onPress: props.onNext }
    : props.hasNextConcept
      ? { label: text.nextConcept, onPress: props.onNextConcept }
      : { label: text.backToPlan, onPress: props.onClose };

  return (
    <View className="flex-row gap-2.5 border-t border-line px-4 pb-safe pt-3">
      {props.firstPage ? null : (
        <View className="flex-1">
          <OutlineButton label={text.back} onPress={props.onBack} />
        </View>
      )}
      <View className="flex-[2]">
        <PrimaryButton label={forward.label} onPress={forward.onPress} />
      </View>
    </View>
  );
}
