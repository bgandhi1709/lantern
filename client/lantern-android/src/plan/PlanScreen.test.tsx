import '@testing-library/react-native/matchers';
import { act, render, screen, userEvent, waitFor } from '@testing-library/react-native';

import { AccessibilityInfo } from 'react-native';

import { api, ApiError } from '../shared/api';
import { clearAll, readValue } from '../shared/storage';
import { createVideoPlayer } from '../test/fakeExpoVideo';
import { AARYA, ROHAN, answerLikeTheApi, registerFamilyOnThisPhone } from '../test/fakeFamily';
import { fakeRestoredSession } from '../test/fakeFirebaseAuth';
import { planProgress } from '../test/planFixtures';
import { LessonScreen } from './LessonScreen';
import { forgetPlans } from './planKeeper';
import { PlanScreen } from './PlanScreen';

jest.mock('../shared/api', () => jest.requireActual('../test/fakeApiModule'));

const get = api.get as jest.Mock;
const post = api.post as jest.Mock;
const onBack = jest.fn();
const onOpenConcept = jest.fn();

async function openPlan(answerPlan?: () => unknown, progress?: unknown) {
  answerLikeTheApi(get, await registerFamilyOnThisPhone());
  if (progress) {
    const real = get.getMockImplementation();
    get.mockImplementation((path: string, schema: { parse: (value: unknown) => unknown }) => {
      if (!path.endsWith('/plan/progress?limit=1')) return real?.(path, schema);
      return progress instanceof Error ? Promise.reject(progress) : Promise.resolve(progress);
    });
  }
  if (answerPlan) {
    const real = get.getMockImplementation();
    get.mockImplementation((path: string, schema: { parse: (value: unknown) => unknown }) =>
      path.endsWith('/plan') ? Promise.resolve().then(answerPlan) : real?.(path, schema),
    );
  }
  fakeRestoredSession();
  const user = userEvent.setup();
  await render(
    <PlanScreen
      childId={AARYA}
      chapterId="zzbk101"
      onBack={onBack}
      onOpenConcept={onOpenConcept}
    />,
  );
  return { user };
}

const planCalls = () =>
  get.mock.calls.filter(
    ([path]: [string]) => path.endsWith('/plan') && !path.includes('/plan/progress'),
  ).length;

beforeEach(async () => {
  await clearAll();
  forgetPlans();
  get.mockReset();
  post.mockReset();
  post.mockResolvedValue(planProgress(false));
  onBack.mockReset();
  onOpenConcept.mockReset();
  createVideoPlayer.mockClear();
});

describe('Plan', () => {
  it('shows the Chapter and its Concepts in the Plan’s order', async () => {
    await openPlan();

    expect(await screen.findByText('Sharing Fairly')).toBeOnTheScreen();
    expect(screen.getByText('Mathematics · Class 6')).toBeOnTheScreen();
    expect(
      screen.getByText('Making equal groups and noticing what is left over.'),
    ).toBeOnTheScreen();
    expect(await screen.findByLabelText('Checked: 0 of 3 Concepts')).toBeOnTheScreen();
    expect(
      screen.getAllByLabelText(/^Concept \d/).map((row) => row.props.accessibilityLabel),
    ).toEqual([
      'Concept 1, Equal shares, not checked yet, the Concept to teach now',
      'Concept 2, Leftovers, not checked yet',
      'Concept 3, Sharing in rows, not checked yet',
    ]);
    expect(get).toHaveBeenCalledWith(
      `/v1/children/${AARYA}/chapters/zzbk101/plan`,
      expect.anything(),
    );
  });

  it('opens the tapped Concept, whatever was checked before it', async () => {
    const { user } = await openPlan();

    await user.press(await screen.findByRole('button', { name: /^Concept 3, Sharing in rows/ }));

    expect(onOpenConcept).toHaveBeenCalledWith('zzbk101-c3');
  });

  it('shows which Concepts are checked, and the first one not checked as the one to teach now', async () => {
    await openPlan(undefined, planProgress(true, 1));

    expect(
      await screen.findByRole('button', { name: 'Concept 1, Equal shares, checked' }),
    ).toBeOnTheScreen();
    expect(
      screen.getByRole('button', {
        name: 'Concept 2, Leftovers, not checked yet, the Concept to teach now',
      }),
    ).toBeOnTheScreen();
    expect(screen.getByLabelText('Checked: 1 of 3 Concepts')).toBeOnTheScreen();
  });

  it('offers no Continue once every Concept is checked', async () => {
    await openPlan(undefined, planProgress(true, 3));
    await screen.findByLabelText('Checked: 3 of 3 Concepts');

    expect(screen.queryByRole('button', { name: /^Continue/ })).not.toBeOnTheScreen();
    expect(screen.queryByRole('button', { name: 'Start' })).not.toBeOnTheScreen();
  });

  it('loads the Plan once: opening a Concept after it asks the API for nothing more', async () => {
    await openPlan();
    await screen.findByText('Sharing Fairly');

    await render(
      <LessonScreen childId={AARYA} chapterId="zzbk101" conceptId="zzbk101-c2" onClose={onBack} />,
    );

    expect(screen.getByText('Before you start')).toBeOnTheScreen();
    expect(planCalls()).toBe(1);
  });

  it('starts fetching the Concepts’ videos into the cache when the Plan opens, one at a time', async () => {
    jest.spyOn(AccessibilityInfo, 'isReduceMotionEnabled').mockResolvedValue(false);
    await openPlan();
    await screen.findByText('Sharing Fairly');

    await waitFor(() => expect(createVideoPlayer).toHaveBeenCalledTimes(2));
    expect(
      createVideoPlayer.mock.calls.map(([source]) => [
        source.uri.split('/').at(-2),
        source.useCaching,
      ]),
    ).toEqual([
      ['zzbk101-c1', true],
      ['zzbk101-c3', true],
    ]);
    expect(createVideoPlayer.mock.calls[0][0].headers).toEqual({
      Authorization: 'Bearer test-token',
    });
    await waitFor(() =>
      createVideoPlayer.mock.results.forEach(({ value }) =>
        expect(value.release).toHaveBeenCalled(),
      ),
    );
  });

  it('fetches no videos when the phone asks for reduced motion', async () => {
    await openPlan();
    await screen.findByText('Sharing Fairly');

    expect(createVideoPlayer).not.toHaveBeenCalled();
  });

  it('says so when the Chapter has no Plan', async () => {
    await openPlan(() => {
      throw new ApiError('plan-not-found', 404);
    });

    expect(await screen.findByText('This Chapter has no Plan yet.')).toBeOnTheScreen();
  });

  it('offers Try again when the Plan cannot load, and loads it again', async () => {
    let fail = true;
    const { user } = await openPlan(() => {
      if (fail) throw new ApiError('network', null);
      return { chapterId: 'zzbk101' };
    });
    expect(await screen.findByText("Can't load the Plan")).toBeOnTheScreen();

    fail = false;
    answerLikeTheApi(get, await registerFamilyOnThisPhone());
    await user.press(screen.getByRole('button', { name: 'Try again' }));

    expect(await screen.findByText('Sharing Fairly')).toBeOnTheScreen();
  });

  it('goes back to the Chapters for another Child picked in the switcher', async () => {
    const { user } = await openPlan();
    await user.press(await screen.findByRole('button', { name: 'Switch child, now Aarya' }));

    await user.press(await screen.findByRole('button', { name: 'Rohan, Class 3' }));

    await waitFor(() => expect(onBack).toHaveBeenCalledTimes(1));
    expect(await readValue('activeChildId')).toBe(ROHAN);
  });

  it('writes nothing when the Plan is only opened', async () => {
    await openPlan();

    expect(await screen.findByRole('button', { name: 'Start' })).toBeOnTheScreen();
    expect(post).not.toHaveBeenCalled();
  });

  it('starts the Plan on Start and opens its first Concept', async () => {
    post.mockResolvedValue(planProgress(true));
    const { user } = await openPlan();

    await user.press(await screen.findByRole('button', { name: 'Start' }));

    await waitFor(() => expect(onOpenConcept).toHaveBeenCalledWith('zzbk101-c1'));
    expect(
      await screen.findByRole('button', { name: 'Continue with Concept 1' }),
    ).toBeOnTheScreen();
    expect(screen.queryByRole('button', { name: 'Start' })).not.toBeOnTheScreen();
    expect(post).toHaveBeenCalledWith(
      `/v1/children/${AARYA}/chapters/zzbk101/plan/progress`,
      expect.anything(),
      { planId: 'plan:zzbk101' },
    );
  });

  it('offers Continue on a Plan already started, which opens the first Concept not checked', async () => {
    const { user } = await openPlan(undefined, planProgress(true, 1));

    await user.press(await screen.findByRole('button', { name: 'Continue with Concept 2' }));

    expect(onOpenConcept).toHaveBeenCalledWith('zzbk101-c2');
    expect(screen.queryByRole('button', { name: 'Start' })).not.toBeOnTheScreen();
    expect(post).not.toHaveBeenCalled();
  });

  it('ignores a second press and Back while Start runs', async () => {
    let finish: (value: unknown) => void = () => undefined;
    post.mockReturnValue(new Promise((resolve) => (finish = resolve)));
    const { user } = await openPlan();

    await user.press(await screen.findByRole('button', { name: 'Start' }));
    await user.press(screen.getByRole('button', { name: 'Starting' }));
    await user.press(screen.getByRole('button', { name: 'Back' }));

    expect(post).toHaveBeenCalledTimes(1);
    expect(onBack).not.toHaveBeenCalled();
    await act(async () => finish(planProgress(true)));
  });

  it('says Start failed, and starts on a second try', async () => {
    post.mockRejectedValueOnce(new ApiError('network', null));
    post.mockResolvedValue(planProgress(true));
    const { user } = await openPlan();

    await user.press(await screen.findByRole('button', { name: 'Start' }));
    expect(await screen.findByText('The Plan could not be started. Try again.')).toBeOnTheScreen();
    await user.press(screen.getByRole('button', { name: 'Start' }));

    expect(
      await screen.findByRole('button', { name: 'Continue with Concept 1' }),
    ).toBeOnTheScreen();
    expect(onOpenConcept).toHaveBeenCalledWith('zzbk101-c1');
  });

  it('still offers Start when what was done cannot be read, since Start is safe to repeat', async () => {
    await openPlan(undefined, new ApiError('network', null));

    expect(await screen.findByRole('button', { name: 'Start' })).toBeOnTheScreen();
  });
});
