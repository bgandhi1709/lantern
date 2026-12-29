import '@testing-library/react-native/matchers';
import { act, fireEvent, render, screen, userEvent, waitFor } from '@testing-library/react-native';

import { AccessibilityInfo } from 'react-native';

import { api, ApiError } from '../shared/api';
import { clearAll } from '../shared/storage';
import { AARYA, answerLikeTheApi, registerFamilyOnThisPhone } from '../test/fakeFamily';
import {
  lastPlayer,
  playerStatus,
  setVideoCacheSizeAsync,
  playersCreated,
  useVideoPlayer,
} from '../test/fakeExpoVideo';
import { fakeRestoredSession } from '../test/fakeFirebaseAuth';
import { planProgress } from '../test/planFixtures';
import { LessonScreen } from './LessonScreen';

import { forgetPlans } from './planKeeper';

jest.mock('../shared/api', () => jest.requireActual('../test/fakeApiModule'));

const get = api.get as jest.Mock;
const post = api.post as jest.Mock;
const PROGRESS = `/v1/children/${AARYA}/chapters/zzbk101/plan/progress`;
const onClose = jest.fn();

async function openLesson(conceptId = 'zzbk101-c1') {
  answerLikeTheApi(get, await registerFamilyOnThisPhone());
  return openLessonAsIs(conceptId);
}

async function openLessonAsIs(conceptId = 'zzbk101-c1') {
  fakeRestoredSession();
  const user = userEvent.setup();
  await render(
    <LessonScreen childId={AARYA} chapterId="zzbk101" conceptId={conceptId} onClose={onClose} />,
  );
  await screen.findByText('Before you start');
  const next = () => user.press(screen.getByRole('button', { name: 'Next' }));
  const toLastPage = async () => {
    for (let page = 0; page < 5; page += 1) await next();
  };
  return { user, next, toLastPage };
}

const progress = () => screen.getByRole('progressbar').props.accessibilityLabel;

beforeEach(async () => {
  await clearAll();
  forgetPlans();
  get.mockReset();
  post.mockReset();
  post.mockResolvedValue(planProgress(true));
  onClose.mockReset();
  (api.source as jest.Mock).mockClear();
  jest.spyOn(AccessibilityInfo, 'isReduceMotionEnabled').mockResolvedValue(false);
});

describe('A Concept, page by page', () => {
  it('starts with what the Parent needs before teaching, and no Back', async () => {
    await openLesson();

    expect(screen.getByText('Concept 1 of 3')).toBeOnTheScreen();
    expect(screen.getByRole('header', { name: 'Equal shares' })).toBeOnTheScreen();
    expect(screen.getByText('What equal shares means, in one line.')).toBeOnTheScreen();
    expect(screen.getByText('Keep it short and let your child do the sharing.')).toBeOnTheScreen();
    expect(screen.getByText('Do not count the same button twice.')).toBeOnTheScreen();
    expect(progress()).toBe('Page 1 of 6');
    expect(screen.queryByRole('button', { name: 'Back' })).toBeNull();
  });

  it('turns through the four steps of the old Lesson, one per page, then Recall', async () => {
    const { next } = await openLesson();

    const seen: string[] = [];
    for (let page = 0; page < 4; page += 1) {
      await next();
      seen.push(screen.getByRole('header', { name: /^Step/ }).props.children.join(''));
    }
    expect(seen).toEqual([
      'Step 1 · Explain it',
      'Step 2 · How the book shows it',
      'Step 3 · Do it together',
      'Step 4 · Quick check',
    ]);
    expect(screen.getByText('Ask how many each cup has now.')).toBeOnTheScreen();

    await next();
    expect(progress()).toBe('Page 6 of 6');
    expect(screen.getByText('Answer: Three each.')).toBeOnTheScreen();
    expect(screen.getAllByText(/^Try at home/)).toHaveLength(1);
  });

  it('goes back a page with Back', async () => {
    const { user, next } = await openLesson();
    await next();
    await next();

    await user.press(screen.getByRole('button', { name: 'Back' }));

    expect(screen.getByRole('header', { name: /^Step 1/ })).toBeOnTheScreen();
  });

  it('records the Concept as opened when it opens', async () => {
    await openLesson();

    await waitFor(() =>
      expect(post).toHaveBeenCalledWith(
        `${PROGRESS}/concepts/zzbk101-c1/opened`,
        expect.anything(),
        undefined,
        expect.anything(),
      ),
    );
  });

  it('offers the next Concept at the end, opens it at its first page and records it', async () => {
    const { user, toLastPage } = await openLesson();
    await toLastPage();

    await user.press(screen.getByRole('button', { name: 'Next Concept' }));

    expect(screen.getByText('Concept 2 of 3')).toBeOnTheScreen();
    expect(screen.getByRole('header', { name: 'Leftovers' })).toBeOnTheScreen();
    expect(progress()).toBe('Page 1 of 6');
    expect(post.mock.calls.map(([path]) => path)).toEqual([
      `${PROGRESS}/concepts/zzbk101-c1/opened`,
      `${PROGRESS}/concepts/zzbk101-c2/opened`,
    ]);
  });

  it('ends the last Concept with Back to the Plan', async () => {
    const { user, toLastPage } = await openLesson('zzbk101-c3');
    await toLastPage();

    await user.press(screen.getByRole('button', { name: 'Back to the Plan' }));

    expect(onClose).toHaveBeenCalledTimes(1);
  });

  it('is a preview before Start, and Start this Plan starts it from the first page', async () => {
    post.mockImplementation((path: string) =>
      Promise.resolve(path === PROGRESS ? planProgress(true) : planProgress(false)),
    );
    const { user, toLastPage } = await openLesson();
    await toLastPage();

    expect(screen.getByText('Start the Plan to teach it')).toBeOnTheScreen();
    await user.press(screen.getByRole('button', { name: 'Start this Plan' }));

    await waitFor(() => expect(progress()).toBe('Page 1 of 6'));
    expect(post).toHaveBeenCalledWith(PROGRESS, expect.anything(), { planId: 'plan:zzbk101' });
    expect(screen.getByRole('button', { name: 'Next' })).toBeEnabled();
    expect(post).toHaveBeenCalledTimes(2);
  });

  it('starts the Plan from a later Concept at Concept 1, which the Start itself records', async () => {
    post.mockImplementation((path: string) =>
      Promise.resolve(path === PROGRESS ? planProgress(true) : planProgress(false)),
    );
    const { user, toLastPage } = await openLesson('zzbk101-c2');
    await toLastPage();

    await user.press(screen.getByRole('button', { name: 'Start this Plan' }));

    await waitFor(() => expect(progress()).toBe('Page 1 of 6'));
    expect(screen.getByText(/Concept 1 of/)).toBeOnTheScreen();
    expect(screen.getByRole('button', { name: 'Next' })).toBeEnabled();
    expect(post).toHaveBeenCalledTimes(2);
  });

  it('says Start failed, and starts on a second try', async () => {
    let fail = true;
    post.mockImplementation((path: string) => {
      if (path !== PROGRESS) return Promise.resolve(planProgress(false));
      return fail
        ? Promise.reject(new ApiError('network', null))
        : Promise.resolve(planProgress(true));
    });
    const { user, toLastPage } = await openLesson();
    await toLastPage();

    await user.press(screen.getByRole('button', { name: 'Start this Plan' }));
    expect(await screen.findByText('The Plan could not be started. Try again.')).toBeOnTheScreen();
    fail = false;
    await user.press(screen.getByRole('button', { name: 'Start this Plan' }));

    await waitFor(() => expect(progress()).toBe('Page 1 of 6'));
  });

  it('blocks nothing when opening the Concept cannot be recorded, and does not try it again', async () => {
    post.mockRejectedValue(new ApiError('network', null));
    answerLikeTheApi(get, await registerFamilyOnThisPhone());
    const real = get.getMockImplementation();
    get.mockImplementation((path: string, schema: unknown) =>
      path.includes('/plan/progress')
        ? Promise.reject(new ApiError('network', null))
        : real?.(path, schema),
    );
    const { toLastPage } = await openLessonAsIs();
    await toLastPage();

    expect(screen.getByRole('button', { name: 'Next Concept' })).toBeEnabled();
    expect(post).toHaveBeenCalledTimes(1);
  });

  it('closes from any page', async () => {
    const { user, next } = await openLesson();
    await next();

    await user.press(screen.getByRole('button', { name: 'Leave the Concept' }));

    expect(onClose).toHaveBeenCalledTimes(1);
  });

  it('keeps one video player across the pages of a Concept, so turning a page does not restart it', async () => {
    const { user, next } = await openLesson();
    await screen.findByTestId('concept-video');
    playersCreated.count = 0;

    for (let page = 0; page < 5; page += 1) await next();
    expect(progress()).toBe('Page 6 of 6');
    expect(lastPlayer.current?.pause).toHaveBeenCalled();

    await user.press(screen.getByRole('button', { name: 'Back' }));

    expect(screen.getByRole('header', { name: /^Step 4/ })).toBeOnTheScreen();
    expect(playersCreated.count).toBe(0);
  });

  it('plays the video at the top on its own, on a loop and muted, with the token in a header', async () => {
    await openLesson();

    expect(await screen.findByTestId('concept-video')).toBeOnTheScreen();
    expect(lastPlayer.current).toEqual(expect.objectContaining({ loop: true, muted: true }));
    expect(lastPlayer.current?.play).toHaveBeenCalled();
    expect(useVideoPlayer).toHaveBeenLastCalledWith(
      expect.objectContaining({
        uri: `https://api.test/v1/children/${AARYA}/chapters/zzbk101/concepts/zzbk101-c1/video`,
        headers: { Authorization: 'Bearer test-token' },
        useCaching: true,
      }),
      expect.any(Function),
    );
    expect(screen.queryByRole('button', { name: /video/i })).toBeNull();
    const page = JSON.stringify(screen.toJSON());
    expect(page.indexOf('playing on a loop')).toBeLessThan(page.indexOf('Before you start'));
  });

  it('caches the video on the phone, capped at 100 MB, so a loop does not download it again', async () => {
    await openLesson();
    await screen.findByTestId('concept-video');

    expect(setVideoCacheSizeAsync).toHaveBeenCalledWith(100 * 1024 * 1024);
    expect(setVideoCacheSizeAsync.mock.invocationCallOrder[0]).toBeLessThan(
      useVideoPlayer.mock.invocationCallOrder[0],
    );
  });

  it('sends the poster as a list, so Android keeps the token header', async () => {
    await openLesson();

    expect((await screen.findByTestId('concept-poster')).props.source).toEqual([
      {
        uri: `https://api.test/v1/children/${AARYA}/chapters/zzbk101/concepts/zzbk101-c1/poster`,
        headers: { Authorization: 'Bearer test-token' },
      },
    ]);
  });

  it('keeps the poster when the video fails, and the text when both fail', async () => {
    await openLesson();
    await screen.findByTestId('concept-video');

    await act(async () => playerStatus('error'));
    expect(screen.queryByTestId('concept-video')).toBeNull();
    expect(screen.getByRole('image', { name: 'Picture for Equal shares' })).toBeOnTheScreen();

    await fireEvent(screen.getByTestId('concept-poster'), 'error');
    expect(screen.queryByRole('image', { name: /Equal shares/ })).toBeNull();
    expect(screen.getByText('Do not count the same button twice.')).toBeOnTheScreen();
  });

  it('shows only the poster when the phone asks for reduced motion', async () => {
    jest.spyOn(AccessibilityInfo, 'isReduceMotionEnabled').mockResolvedValue(true);
    await openLesson();

    expect(
      await screen.findByRole('image', { name: 'Picture for Equal shares' }),
    ).toBeOnTheScreen();
    expect(screen.queryByTestId('concept-video')).toBeNull();
  });

  it('asks for no video for a Concept that has none', async () => {
    await openLesson('zzbk101-c2');

    expect(screen.queryByTestId('concept-video')).toBeNull();
    expect(api.source).not.toHaveBeenCalled();
  });
});
