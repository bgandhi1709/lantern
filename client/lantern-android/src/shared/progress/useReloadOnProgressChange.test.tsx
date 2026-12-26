import { act, renderHook } from '@testing-library/react-native';

import { markProgressChanged } from './progressChanges';
import { useReloadOnProgressChange } from './useReloadOnProgressChange';

let mockFocused = true;
jest.mock('expo-router', () => ({ useIsFocused: () => mockFocused }));

const reload = jest.fn();

async function leaveAndReturn(rerender: (props: object) => Promise<void>, change: boolean) {
  mockFocused = false;
  await rerender({});
  if (change) markProgressChanged();
  mockFocused = true;
  await rerender({});
}

beforeEach(() => {
  mockFocused = true;
  reload.mockReset();
});

describe('a screen that shows progress, coming back from another screen', () => {
  it('reads again once when progress changed while it was away', async () => {
    const { rerender } = await renderHook(() => useReloadOnProgressChange(true, reload));

    await leaveAndReturn(rerender, true);

    expect(reload).toHaveBeenCalledTimes(1);
  });

  it('does not read again when nothing changed', async () => {
    const { rerender } = await renderHook(() => useReloadOnProgressChange(true, reload));

    await leaveAndReturn(rerender, false);

    expect(reload).not.toHaveBeenCalled();
  });

  it('does not read again for a change it made and saw itself', async () => {
    const { result, rerender } = await renderHook(() => useReloadOnProgressChange(true, reload));
    markProgressChanged();
    await act(async () => result.current());

    await leaveAndReturn(rerender, false);

    expect(reload).not.toHaveBeenCalled();
  });

  it('does nothing while it is switched off', async () => {
    const { rerender } = await renderHook(() => useReloadOnProgressChange(false, reload));

    await leaveAndReturn(rerender, true);

    expect(reload).not.toHaveBeenCalled();
  });
});
