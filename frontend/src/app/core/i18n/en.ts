export const en = {
  'app.name': '360° Assessment',
  'app.tagline': 'Feedback from every side',

  'common.cancel': 'Cancel',
  'common.save': 'Save',
  'common.create': 'Create',
  'common.back': 'Back',
  'common.retry': 'Retry',
  'common.loading': 'Loading…',
  'common.close': 'Close',

  'lang.switch': 'Мова: українська',
  'theme.title': 'Theme',
  'theme.system': 'System',
  'theme.light': 'Light',
  'theme.dark': 'Dark',

  'role.Admin': 'Admin',
  'role.Employee': 'Employee',

  'nav.main': 'Workspace',
  'nav.admin': 'Administration',
  'nav.home': 'Home',
  'nav.menu': 'Menu',

  'nav.assignments': 'My Assignments',
  'nav.assignmentsDesc': 'Questionnaires you need to fill in',

  'relation.Self': 'Self',
  'relation.Manager': 'Manager',
  'relation.Peer': 'Peer',
  'relation.Subordinate': 'Subordinate',
  'relation.you.Self': 'Self-assessment',
  'relation.you.Manager': 'You are Manager',
  'relation.you.Peer': 'You are Peer',
  'relation.you.Subordinate': 'You are Subordinate',

  'assignments.cycle': 'Cycle: {name}',
  'assignments.progress': 'questionnaires submitted',
  'assignments.reviewee': 'Whom to assess',
  'assignments.role': 'Your role',
  'assignments.status': 'Status',
  'assignments.submitted': 'Submitted',
  'assignments.pending': 'Not submitted',
  'assignments.fill': 'Fill in',
  'assignments.view': 'View',
  'assignments.emptyTitle': 'Nothing to fill in',
  'assignments.emptyText':
    'There is no Active Cycle right now. Questionnaires appear here when Admin starts a Cycle.',

  'questionnaire.about': 'Assessment of',
  'questionnaire.openQuestions': 'Open questions',
  'questionnaire.scaleLow': '1 — not at all',
  'questionnaire.scaleHigh': '5 — completely',
  'questionnaire.textPlaceholder': 'Your answer',
  'questionnaire.selfHint':
    'This is your self-assessment. Answer honestly — it is compared with how others see you.',
  'questionnaire.readOnly':
    'This questionnaire has been submitted. Answers can no longer be changed.',
  'questionnaire.remaining': '{count} questions left',
  'questionnaire.ready': 'All questions answered',
  'questionnaire.submit': 'Submit',
  'questionnaire.confirmTitle': 'Submit questionnaire?',
  'questionnaire.confirmText': 'After submitting you will not be able to change your answers.',
  'questionnaire.sent': 'Questionnaire submitted. Thank you!',

  'user.logout': 'Sign out',

  'login.title': 'Sign in',
  'login.subtitle': 'Use your work email to continue',
  'login.email': 'Email',
  'login.password': 'Password',
  'login.showPassword': 'Show password',
  'login.hidePassword': 'Hide password',
  'login.submit': 'Sign in',
  'login.invalid': 'Invalid email or password.',
  'login.tooMany': 'Too many attempts. Try again in a minute.',
  'login.demo': 'Demo users',
  'login.emailRequired': 'Enter your email',
  'login.emailInvalid': 'Enter a valid email',
  'login.passwordRequired': 'Enter your password',

  'session.expired': 'Your session has expired. Please sign in again.',
  'access.denied': 'This page is available to Admin only.',

  'home.greeting': 'Hello, {name}',
  'home.subtitle': 'Here is what you can do today.',

  'error.network': 'Server is unavailable. Check your connection and try again.',
  'error.generic': 'Something went wrong. Please try again.',
  'error.400': 'Some fields are invalid.',
  'error.403': 'You do not have access to this action.',
  'error.404': 'Not found.',
  'error.409': 'The action conflicts with the current state.',
};

export type TranslationKey = keyof typeof en;
