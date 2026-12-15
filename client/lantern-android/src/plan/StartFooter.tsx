import { View } from 'react-native';

import { useStrings } from '../shared/i18n';
import { ErrorText } from '../shared/ui/ErrorText';
import { PrimaryButton } from '../shared/ui/PrimaryButton';
import type { StartStatus } from './usePlanStart';

type Props = {
  status: Exclude<StartStatus, 'unknown'>;
  onStart: () => void;
  onContinue: () => void;
};

export function StartFooter({ status, onStart, onContinue }: Props) {
  const text = useStrings().plan.start;

  return (
    <View className="gap-2 border-t border-line px-4 pb-safe pt-3">
      {status === 'failed' ? <ErrorText>{text.failed}</ErrorText> : null}
      {status === 'started' ? (
        <PrimaryButton label={text.continue} onPress={onContinue} />
      ) : (
        <PrimaryButton
          label={status === 'starting' ? text.starting : text.action}
          disabled={status === 'starting'}
          onPress={onStart}
        />
      )}
    </View>
  );
}
