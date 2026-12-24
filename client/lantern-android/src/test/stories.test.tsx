import fs from 'node:fs';
import path from 'node:path';

import '@testing-library/react-native/matchers';
import { render, screen } from '@testing-library/react-native';
import { withBackgrounds } from '@storybook/addon-ondevice-backgrounds';
import { composeStories } from '@storybook/react';
import { isValidElement } from 'react';
import type { ComponentType } from 'react';

import preview from '../../.rnstorybook/preview';
import { en } from '../shared/i18n/en';
import { colors } from '../shared/ui/theme';

const src = path.resolve(__dirname, '..');

type StoryModule = Parameters<typeof composeStories>[0];
const storiesOf = (file: string) =>
  composeStories(jest.requireActual<StoryModule>(file), preview) as Record<string, ComponentType>;

const filesUnder = (dir: string): string[] =>
  fs
    .readdirSync(dir, { withFileTypes: true })
    .flatMap((entry) =>
      entry.isDirectory() ? filesUnder(path.join(dir, entry.name)) : [path.join(dir, entry.name)],
    );

const relative = (file: string) => path.relative(src, file);
const storyFiles = filesUnder(src).filter((file) => file.endsWith('.stories.tsx'));

// The states the Parent can reach on these screens. A state with no story is a state nobody reviews.
const requiredStories: Record<string, string[]> = {
  'plan/PlanView.stories.tsx': [
    'Ready',
    'Started',
    'ConceptOneChecked',
    'EveryConceptChecked',
    'ProgressUnknown',
    'Loading',
    'Failed',
    'NoPlan',
    'SwitcherOpen',
    'SwitchFailed',
    'LongLabels',
    'Dark',
    'LargestText',
  ],
  'plan/LessonView.stories.tsx': [
    'BeforeYouStart',
    'Explain',
    'QuickCheck',
    'Recall',
    'LastConceptRecall',
    'RecallBeforeStart',
    'RecallStartFailed',
    'Loading',
    'Failed',
    'LongLabels',
    'Dark',
    'LargestText',
  ],
  'plan/ConceptVideoView.stories.tsx': [
    'LoopingWithPoster',
    'PosterOnlyForReducedMotionOrAFailedVideo',
    'PosterFailedVideoOnly',
    'WaitingForTheCache',
  ],
  'plan/LessonFooter.stories.tsx': [
    'FirstPage',
    'MiddlePage',
    'LastPageBeforeStart',
    'LastPageStarting',
    'LastPageNextConcept',
    'LastPageLastConcept',
    'LastPageNextConcept',
    'LastPageLastConcept',
  ],
  'plan/StartPlanCard.stories.tsx': ['BeforeStart', 'StartFailed'],
  'plan/ConceptRow.stories.tsx': [
    'Current',
    'NotChecked',
    'Checked',
    'ProgressUnknown',
    'LongName',
  ],
  'plan/StageChip.stories.tsx': ['Reached', 'NotYet'],
  'plan/StartFooter.stories.tsx': [
    'NotStarted',
    'Starting',
    'Failed',
    'Started',
    'StartedEveryConceptChecked',
  ],
  'plan/PlanChapterCard.stories.tsx': ['Default', 'NotStarted', 'ProgressUnknown', 'LongTitle'],
  'shared/ui/ConceptBar.stories.tsx': [
    'SomeChecked',
    'NothingYet',
    'EveryConceptChecked',
    'AWholeSubject',
  ],
  'auth/StartView.stories.tsx': ['Idle', 'SigningIn', 'Failed'],
  'auth/OpeningScreen.stories.tsx': ['Playing', 'Loading', 'LoadingStill'],
  'auth/GoogleButton.stories.tsx': ['Idle', 'Busy'],
  'auth/SignedInView.stories.tsx': [
    'Checking',
    'Waking',
    'NotRegistered',
    'Unreachable',
    'Registered',
  ],
  'shared/ui/PrimaryButton.stories.tsx': ['Default', 'Disabled', 'LongLabel'],
  'shared/ui/TextField.stories.tsx': [
    'Empty',
    'Filled',
    'LongLabel',
    'Secret',
    'WithError',
    'Numeric',
  ],
  'shared/ui/ChoiceRow.stories.tsx': ['Unselected', 'Selected', 'Radio', 'LongTitle'],
  'shared/ui/ErrorText.stories.tsx': ['Default', 'Centered', 'LongMessage'],
  'shared/ui/ScreenHeading.stories.tsx': ['Default', 'BelowAStepHeader', 'LongIntro'],
  'shared/ui/TopBar.stories.tsx': ['Default', 'LongTitle'],
  'shared/ui/CheckRow.stories.tsx': ['Unchecked', 'Checked', 'LongLabel', 'WithoutIcon'],
  'shared/ui/OutlineButton.stories.tsx': ['WithIcon', 'WithoutIcon', 'Danger', 'LongLabel'],
  'registration/NoticeView.stories.tsx': ['Default'],
  'shared/ui/Picker.stories.tsx': ['Empty', 'Selected', 'WithHint', 'WithoutIcon', 'LongLabel'],
  'registration/ChildFields.stories.tsx': ['Empty', 'Filled', 'SscBoard', 'LongName'],
  'registration/ChildCard.stories.tsx': [
    'Optional',
    'NeedsMore',
    'Ready',
    'Open',
    'OpenAndEmpty',
    'LongName',
  ],
  'addChild/AddChildView.stories.tsx': [
    'Empty',
    'Ready',
    'SscBoard',
    'Adding',
    'LimitReached',
    'ClassNotAvailable',
    'Unreachable',
    'Other',
  ],
  'registration/FirstChildView.stories.tsx': [
    'Empty',
    'Ready',
    'SscBoard',
    'ExtraNotStarted',
    'ExtraHalfFilled',
    'ExtraHalfFilledOpen',
    'ExtraReady',
    'SixChildren',
    'Finishing',
    'Unreachable',
    'ClassNotAvailable',
    'SomethingWentWrong',
  ],
  'registration/RecoveryCodeView.stories.tsx': [
    'MakingTheCode',
    'CouldNotMakeTheCode',
    'NotSavedYet',
    'ShareFailed',
    'EmailedNotTicked',
    'Saved',
  ],
  'registration/RecoveryCodeCard.stories.tsx': ['Default', 'WidestLetters'],
  'registration/BoardView.stories.tsx': ['NothingPicked', 'CbsePicked', 'SscPicked'],
  'registration/BoardCard.stories.tsx': ['Unselected', 'Selected', 'LongLabel'],
  'registration/AboutYouView.stories.tsx': ['Empty', 'RegionOnly', 'AgreedOnly', 'Ready'],
  'registration/StepHeader.stories.tsx': ['Step1', 'Step2', 'Step3', 'Step4', 'Step3NoBack'],
  'registration/GoogleAccountCard.stories.tsx': ['Default', 'LongValues'],
  'home/HomeView.stories.tsx': [
    'Default',
    'WithWelcomeBanner',
    'Loading',
    'Failed',
    'SwitcherOpen',
    'SixChildren',
    'Locked',
    'FamilyLoading',
    'FamilyFailed',
  ],
  'home/FamilyStatus.stories.tsx': ['Loading', 'Failed'],
  'home/SubjectList.stories.tsx': ['Ready', 'Loading', 'Failed'],
  'home/SubjectRow.stories.tsx': ['Default', 'OneChapter', 'LongName', 'SocialScience'],
  'home/ChildSheet.stories.tsx': ['TwoChildren', 'SixChildren'],
  'home/ChildRow.stories.tsx': ['Unselected', 'Selected', 'LongName'],
  'home/ChildSwitcherButton.stories.tsx': ['Default', 'LongName'],
  'home/WelcomeBanner.stories.tsx': ['Default', 'LongName'],
  'home/ChildAvatar.stories.tsx': ['Small', 'Large'],
  'home/HomeHeader.stories.tsx': ['Default'],
  'shared/ui/OptionGroup.stories.tsx': ['Theme', 'TextSize', 'LongLabels'],
  'settings/FamilyRow.stories.tsx': ['Unlock', 'StartAgain', 'DeleteChild', 'DeleteFamily'],
  'deletion/ChildChoices.stories.tsx': ['NothingPicked', 'Picked', 'LongName'],
  'deletion/OnlyChildNotice.stories.tsx': ['Default'],
  'deletion/DeleteChildConfirmView.stories.tsx': [
    'Loading',
    'LoadFailed',
    'OnlyChild',
    'NothingPicked',
    'Picked',
    'NameTyped',
    'Sending',
    'EmailNotSent',
    'LongName',
    'Dark',
    'LargestText',
  ],
  'deletion/DeleteCodeView.stories.tsx': [
    'Empty',
    'Typing',
    'Checking',
    'Verified',
    'WrongCode',
    'ExpiredCode',
    'TooSoon',
    'Resent',
    'Deleting',
    'DeleteFailed',
    'ForTheFamily',
    'Dark',
    'LargestText',
  ],
  'shared/ui/WarningCard.stories.tsx': ['Default', 'LongText'],
  'settings/SettingsGroup.stories.tsx': ['Open', 'Closed', 'LongTitle'],
  'settings/SettingRow.stories.tsx': ['Closed', 'Open', 'LongValue'],
  'settings/SearchField.stories.tsx': ['Empty', 'Typed'],
  'unlock/UnlockView.stories.tsx': [
    'Typing',
    'Opening',
    'WrongCode',
    'WaitingAfterWrongTry',
    'LoadingFamily',
    'CannotReachLantern',
    'SomethingWentWrong',
  ],
  'unlock/StartAgainView.stories.tsx': ['Default'],
  'deletion/DeleteFamilyConfirmView.stories.tsx': [
    'Default',
    'Loading',
    'WithoutNames',
    'Typing',
    'Typed',
    'Sending',
    'EmailNotSent',
    'LongNames',
    'Dark',
    'LargestText',
  ],
  'settings/SchemeCard.stories.tsx': ['Unselected', 'Selected', 'LongNote'],
  'settings/PreviewCard.stories.tsx': ['Default'],
  'settings/SettingsView.stories.tsx': [
    'Default',
    'DarkTeal',
    'BlueLargeText',
    'GrayDark',
    'GoldenLargestText',
    'FamilyLocked',
    'ThemeOpen',
    'ColourOpen',
    'PreviewOpen',
    'AppSettingsCollapsed',
    'FamilyManagementCollapsed',
    'SearchDark',
    'SearchDelete',
    'NothingFound',
  ],
  'home/HomeTabs.stories.tsx': ['Default'],
  'home/AddChildRow.stories.tsx': ['Default'],
  'home/UnlockNotice.stories.tsx': ['Default'],
  'home/ComingNextView.stories.tsx': ['Default'],
  'home/ChildPill.stories.tsx': ['Default', 'LongName'],
  'home/ChapterCard.stories.tsx': [
    'NotStarted',
    'Planned',
    'SecondAttempt',
    'SomeChecked',
    'Checked',
    'NoConceptCount',
    'LongTitle',
    'LongSummary',
  ],
  'home/ChaptersSummaryCard.stories.tsx': ['Mixed', 'NothingStarted', 'FortyFourChapters'],
  'home/ChapterSearch.stories.tsx': ['Empty', 'Filled'],
  'shared/ui/PagingFooter.stories.tsx': ['LoadingMore', 'Failed'],
  'home/CheckRow.stories.tsx': ['NeedsPractice', 'Strong', 'AllRight', 'LongConceptNames'],
  'home/AttemptCard.stories.tsx': ['Planned', 'Checked', 'CheckedWithRetry'],
  'home/ChapterHistoryHeader.stories.tsx': ['Planned', 'Checked'],
  'home/ChapterHistoryView.stories.tsx': [
    'Ready',
    'Loading',
    'Failed',
    'NoAttempts',
    'LoadingMore',
    'LoadMoreFailed',
  ],
  'home/SubjectPill.stories.tsx': ['Default', 'LongName'],
  'home/SubjectOption.stories.tsx': ['Unselected', 'Selected', 'OneChapter', 'LongName'],
  'home/SubjectSheet.stories.tsx': ['ThreeSubjects', 'LastSelected', 'TenSubjects'],
  'home/ChaptersView.stories.tsx': [
    'Ready',
    'Loading',
    'Failed',
    'LoadingTheChild',
    'Searching',
    'NoMatch',
    'LoadingMore',
    'LoadMoreFailed',
    'SwitcherOpen',
    'SubjectSheetOpen',
    'SixChildren',
  ],
};

// A component file with no story of its own must say why, so the list stays short and honest.
const withoutStory: Record<string, string> = {
  'auth/AuthGate.tsx': 'routes by session state; the screens it picks have the stories',
  'auth/AuthProvider.tsx': 'context provider with no look of its own',
  'auth/StartScreen.tsx': 'container for StartView, which has the stories',
  'registration/AboutYouScreen.tsx': 'container for AboutYouView, which has the stories',
  'shared/analytics/RouteTracker.tsx': 'renders nothing; reports the route in front',
  'registration/BoardScreen.tsx': 'container for BoardView, which has the stories',
  'settings/AppSettings.tsx': 'the App settings group of SettingsView, whose stories show it',
  'settings/SchemeGrid.tsx': 'the colour cards of AppSettings, whose SettingsView stories show it',
  'settings/FamilyManagement.tsx':
    'the Family management group of SettingsView, whose stories show it',
  'unlock/UnlockScreen.tsx': 'container for UnlockView, which has the stories',
  'unlock/StartAgainScreen.tsx': 'container for StartAgainView, which has the stories',
  'deletion/DeletionPage.tsx':
    'the page shell of DeleteChildConfirmView, DeleteFamilyConfirmView and DeleteCodeView, whose stories show it',
  'deletion/EmailNote.tsx':
    'the email line of DeleteChildConfirmView and DeleteFamilyConfirmView, whose stories show it',
  'deletion/SendCodeButtons.tsx':
    'the footer of DeleteChildConfirmView and DeleteFamilyConfirmView, whose stories show it',
  'deletion/DeleteFamilyScreen.tsx':
    'container for DeleteFamilyConfirmView and DeleteCodeView, which have the stories',
  'registration/FirstChildScreen.tsx': 'container for FirstChildView, which has the stories',
  'addChild/AddChildScreen.tsx': 'container for AddChildView, which has the stories',
  'registration/MoreChildren.tsx':
    'the More children section of FirstChildView, whose stories show it',
  'registration/ChildFormFooter.tsx':
    'the footer of FirstChildView and AddChildView, whose stories show it',
  'registration/ChildStepLayout.tsx':
    'the page shell of FirstChildView and AddChildView, whose stories show it',
  'auth/RegisteredContext.tsx': 'context provider with no look of its own',
  'registration/RecoveryCodeScreen.tsx': 'container for RecoveryCodeView, which has the stories',
  'shared/ui/BackButton.tsx':
    'the back arrow shown inside StepHeader, NoticeView and ComingNextView',
  'registration/RegistrationDraft.tsx': 'context provider with no look of its own',
  'registration/RegistrationFlow.tsx':
    'moves between the registration steps, which have the stories',
  'auth/SignedInRoute.tsx': 'container for SignedInView, which has the stories',
  'auth/IntroLayer.tsx': 'animation layer shown inside OpeningScreen',
  'auth/IntroMark.tsx': 'animation of Mark, shown inside OpeningScreen',
  'shared/ui/PageTurnLoader.tsx': 'loader shown inside OpeningScreen and LoadingOverlay',
  'shared/ui/FadeIn.tsx': 'animation wrapper with no look of its own',
  'shared/ui/icons.tsx': 'SVG parts used by the screens and their components',
  'shared/ui/markParts.tsx': 'SVG parts of Mark',
  'home/HomeScreen.tsx': 'container for HomeView, which has the stories',
  'home/ChaptersScreen.tsx': 'container for ChaptersView, which has the stories',
  'home/ChapterHistoryScreen.tsx': 'container for ChapterHistoryView, which has the stories',
  'plan/PlanScreen.tsx': 'container for PlanView, which has the stories',
  'plan/LessonScreen.tsx': 'container for LessonView, which has the stories',
  'plan/ConceptVideoPlayer.tsx':
    'the native player that loops inside ConceptVideoView, which has the stories; it needs a real video',
  'plan/ConceptVideo.tsx': 'container for ConceptVideoView, which has the stories',
  'home/homeIcons.tsx': 'SVG parts used by the Home components',
  'deletion/DeleteChildScreen.tsx':
    'container for the Delete a child views, which have the stories',
  'settings/SettingsScreen.tsx': 'container for SettingsView, which has the stories',
  'shared/theme/LookProvider.tsx': 'provider with nothing to draw; the Appearance stories use it',
  'shared/theme/ThemeProvider.tsx':
    'provider with nothing to draw; the Appearance stories show every look',
};

describe('the stories', () => {
  it.each(Object.entries(requiredStories))('%s has a story for every state', (file, names) => {
    const exported = Object.keys(jest.requireActual<object>(path.join(src, file)));

    expect(exported).toEqual(expect.arrayContaining(names));
  });

  it('give every component a story, or a reason it has none', () => {
    const components = filesUnder(src)
      .filter((file) => file.endsWith('.tsx') && !/\.(test|stories)\.tsx$/.test(file))
      .map(relative)
      .filter((file) => !file.startsWith('test/'));

    const missing = components.filter(
      (file) =>
        !withoutStory[file] &&
        !fs.existsSync(path.join(src, file.replace(/\.tsx$/, '.stories.tsx'))),
    );

    expect(missing).toEqual([]);
  });

  it('do not list a component that now has a story, or no longer exists', () => {
    const stale = Object.keys(withoutStory).filter(
      (file) =>
        !fs.existsSync(path.join(src, file)) ||
        fs.existsSync(path.join(src, file.replace(/\.tsx$/, '.stories.tsx'))),
    );

    expect(stale).toEqual([]);
  });

  it('sit on the ground colour, because the Backgrounds addon only paints when its decorator is set', () => {
    expect(preview.decorators).toEqual(expect.arrayContaining([withBackgrounds]));
    const { default: name, values } = preview.parameters?.backgrounds ?? {};
    expect(values.find((background: { name: string }) => background.name === name)?.value).toBe(
      colors.ground,
    );
  });

  it('show the Opening mark and name while the intro plays, not a blank first frame', async () => {
    const { Playing } = storiesOf(path.join(src, 'auth/OpeningScreen.stories.tsx'));

    await render(<Playing />);

    expect(screen.getByText('Lantern')).toBeVisible();
    expect(screen.getByRole('image')).toBeVisible();
  });

  it('show the state each one is named for', async () => {
    const { Failed, SigningIn } = storiesOf(path.join(src, 'auth/StartView.stories.tsx'));

    await render(<Failed />);
    expect(screen.getByText("Couldn't sign in. Try again.")).toBeOnTheScreen();

    await render(<SigningIn />);
    expect(screen.getByRole('button', { name: 'Signing in…' })).toBeDisabled();
  });

  it('show what the signed-in Parent sees for each answer from the API', async () => {
    const { Waking, NotRegistered, Unreachable, Registered } = storiesOf(
      path.join(src, 'auth/SignedInView.stories.tsx'),
    );

    await render(<Waking />);
    expect(screen.getByText(en.opening.waking)).toBeOnTheScreen();

    await render(<NotRegistered />);
    expect(screen.getByText(en.registration.about.heading)).toBeOnTheScreen();

    await render(<Unreachable />);
    expect(screen.getByRole('button', { name: en.opening.tryAgain })).toBeOnTheScreen();

    await render(<Registered />);
    expect(screen.getByText(en.home.greeting.morning('Asha'))).toBeOnTheScreen();
  });

  it.each(storyFiles.map((file) => [relative(file), file]))(
    '%s passes no React element as an arg',
    (_name, file) => {
      // Storybook walks an element's internals to infer arg types and throws on React Navigation's context.
      const { default: meta, ...stories } = jest.requireActual<{
        default: { args?: object };
        [story: string]: { args?: object };
      }>(file);
      const args = [meta, ...Object.values(stories)].flatMap((entry) =>
        Object.values(entry.args ?? {}),
      );

      expect(args.filter((arg) => isValidElement(arg))).toEqual([]);
    },
  );

  describe.each(storyFiles.map((file) => [relative(file), file]))('%s', (_name, file) => {
    const stories = storiesOf(file);

    it.each(Object.entries(stories))('renders %s', async (_story, Story) => {
      await render(<Story />);

      expect(screen.toJSON()).not.toBeNull();
    });
  });
});
