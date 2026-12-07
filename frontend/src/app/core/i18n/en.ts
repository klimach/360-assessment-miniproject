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
