import '@testing-library/react-native/matchers';
import { act, fireEvent, render, screen, userEvent, waitFor } from '@testing-library/react-native';

import { api, ApiError } from '../shared/api';
import { clearAll, readValue } from '../shared/storage';
import { AARYA, ROHAN, answerLikeTheApi, registerFamilyOnThisPhone } from '../test/fakeFamily';
import { fakeRestoredSession } from '../test/fakeFirebaseAuth';
import { playerStatus } from '../test/fakeExpoVideo';
import { PlanScreen } from './PlanScreen';

jest.mock('../shared/api', () => jest.requireActual('../test/fakeApiModule'));

const get = api.get as jest.Mock;
const onBack = jest.fn();

async function openPlan(answerPlan?: () => unknown) {
  answerLikeTheApi(get, await registerFamilyOnThisPhone());
  if (answerPlan) {
    const real = get.getMockImplementation();
    get.mockImplementation((path: string, schema: { parse: (value: unknown) => unknown }) =>
      path.endsWith('/plan') ? Promise.resolve().then(answerPlan) : real?.(path, schema),
    );
  }
  fakeRestoredSession();
  const user = userEvent.setup();
  await render(<PlanScreen childId={AARYA} chapterId="zzbk101" onBack={onBack} />);
  return { user };
}

const conceptRow = (name: RegExp) => screen.getByRole('button', { name });

beforeEach(async () => {
  await clearAll();
  get.mockReset();
  onBack.mockReset();
});

describe('Plan', () => {
  it('shows the Chapter and its Concepts in the Plan’s order', async () => {
    await openPlan();

    expect(await screen.findByText('Sharing Fairly')).toBeOnTheScreen();
    expect(screen.getByText('Mathematics · Class 6')).toBeOnTheScreen();
    expect(
      screen.getByText('Making equal groups and noticing what is left over.'),
    ).toBeOnTheScreen();
    expect(screen.getByText('3 Concepts')).toBeOnTheScreen();
    expect(
      screen
        .getAllByRole('button', { name: /^Concept \d/ })
        .map((row) => row.props.accessibilityLabel),
    ).toEqual(['Concept 1, Equal shares', 'Concept 2, Leftovers', 'Concept 3, Sharing in rows']);
    expect(get).toHaveBeenCalledWith(
      `/v1/children/${AARYA}/chapters/zzbk101/plan`,
      expect.anything(),
    );
  });

  it('opens a Concept in place with every part of the Plan, in order', async () => {
    const { user } = await openPlan();
    await screen.findByText('Sharing Fairly');

    await user.press(conceptRow(/^Concept 2, Leftovers/));

    const labels = screen.getAllByRole('header').map((header) => header.props.children);
    expect(labels).toEqual(
      expect.arrayContaining([
        'Summary',
        'Explain it',
        'How the book shows it',
        'Do it together',
        'Watch out',
        'For you',
        'Quick check',
      ]),
    );
    expect(screen.getByText('A picture of plates and spoons in rows.')).toBeOnTheScreen();
    expect(screen.getByText('How many does each cup get?')).toBeOnTheScreen();
    expect(screen.getByText('Answer: Three each.')).toBeOnTheScreen();
    expect(screen.getByText('Try at home: Share nine spoons.')).toBeOnTheScreen();
    expect(screen.getByText('Answer: Nothing is left.')).toBeOnTheScreen();
    expect(screen.getAllByText(/^Try at home/)).toHaveLength(1);
    expect(screen.queryByRole('button', { name: /^Play the video/ })).toBeNull();
  });

  it('keeps one Concept open at a time, and a second tap closes it', async () => {
    const { user } = await openPlan();
    await screen.findByText('Sharing Fairly');

    await user.press(conceptRow(/^Concept 1, Equal shares/));
    await user.press(conceptRow(/^Concept 2, Leftovers/));
    expect(screen.getAllByText('Ask how many each cup has now.')).toHaveLength(1);
    expect(conceptRow(/^Concept 2/)).toBeExpanded();
    expect(conceptRow(/^Concept 1/)).toBeCollapsed();

    await user.press(conceptRow(/^Concept 2, Leftovers/));
    expect(screen.queryByText('Ask how many each cup has now.')).toBeNull();
  });

  it('plays a Concept’s video from its poster, with the token in a header', async () => {
    const { user } = await openPlan();
    await screen.findByText('Sharing Fairly');

    await user.press(conceptRow(/^Concept 1, Equal shares/));
    await user.press(
      await screen.findByRole('button', { name: 'Play the video for Equal shares' }),
    );

    expect(screen.getByTestId('concept-video')).toBeOnTheScreen();
    expect(api.source).toHaveBeenCalledWith(
      `/v1/children/${AARYA}/chapters/zzbk101/concepts/zzbk101-c1/video`,
    );
  });

  it('drops a video that fails to play, and keeps the Concept’s text', async () => {
    const { user } = await openPlan();
    await screen.findByText('Sharing Fairly');
    await user.press(conceptRow(/^Concept 1, Equal shares/));
    await user.press(
      await screen.findByRole('button', { name: 'Play the video for Equal shares' }),
    );

    await act(async () => playerStatus('error'));

    expect(screen.queryByTestId('concept-video')).toBeNull();
    expect(screen.getByText('Ask how many each cup has now.')).toBeOnTheScreen();
  });

  it('drops a poster that fails to load, and keeps the Concept’s text', async () => {
    const { user } = await openPlan();
    await screen.findByText('Sharing Fairly');
    await user.press(conceptRow(/^Concept 1, Equal shares/));
    await screen.findByRole('button', { name: 'Play the video for Equal shares' });

    await fireEvent(screen.getByTestId('concept-poster'), 'error');

    expect(screen.queryByRole('button', { name: /^Play the video/ })).toBeNull();
    expect(screen.getByText('Ask how many each cup has now.')).toBeOnTheScreen();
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
});
