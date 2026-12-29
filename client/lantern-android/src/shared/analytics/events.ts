export const SCREEN_NAMES = [
  'about-you',
  'privacy-notice',
  'board',
  'recovery-code',
  'first-child',
  'home',
  'chapters',
  'chapter-history',
  'plan',
  'lesson',
  'add-child',
  'appearance',
  'unlock',
  'start-again',
  'delete-child',
  'delete-family',
  'coming-next',
] as const;

export const TAP_NAMES = [
  'switch-google-account',
  'about-continue',
  'board-continue',
  'share-recovery-code',
  'recovery-continue',
  'finish-registration',
  'add-child',
  'switch-child',
  'open-subject',
  'open-chapter-history',
  'open-plan',
  'open-concept',
  'start-plan',
  'continue-plan',
  'next-concept',
  'start-plan-from-lesson',
  'open-settings',
  'change-appearance',
  'unlock',
  'start-again',
  'delete-child',
  'delete-family',
  'sign-out',
] as const;

export const REGISTRATION_STEPS = ['about-you', 'board', 'recovery-code', 'first-child'] as const;

export type ScreenName = (typeof SCREEN_NAMES)[number];
export type TapName = (typeof TAP_NAMES)[number];
export type RegistrationStep = (typeof REGISTRATION_STEPS)[number];
export type RegistrationState = 'reached' | 'finished';
