import { Text, View } from 'react-native';

import { useStrings } from '../shared/i18n';
import { ErrorText } from '../shared/ui/ErrorText';
import { PrimaryButton } from '../shared/ui/PrimaryButton';
import type { StartStatus } from './usePlanProgress';

type Props = {
  status: Exclude<StartStatus, 'unknown'>;
  continueLabel: string | null;
  onStart: () => void;
  onContinue: () => void;
};

export function StartFooter({ status, continueLabel, onStart, onContinue }: Props) {
  const text = useStrings().plan.start;

  if (status === 'started') {
    return continueLabel === null ? null : (
      <View className="border-t border-line px-4 pb-safe pt-3">
        <PrimaryButton label={continueLabel} onPress={onContinue} />
      </View>
    );
  }

  return (
    <View className="gap-2 border-t border-line px-4 pb-safe pt-3">
      {status === 'failed' ? (
        <ErrorText>{text.failed}</ErrorText>
      ) : (
        <Text className="text-center lantern-hint">{text.notStarted}</Text>
      )}
      <PrimaryButton
        label={status === 'starting' ? text.starting : text.action}
        disabled={status === 'starting'}
        onPress={onStart}
      />
    </View>
  );
}
