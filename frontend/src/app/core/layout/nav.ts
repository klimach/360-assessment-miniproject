import { TranslationKey } from '../i18n/en';

export interface NavItem {
  path: string;
  icon: string;
  label: TranslationKey;
  description?: TranslationKey;
  admin?: boolean;
}

export const NAV_ITEMS: NavItem[] = [
  { path: '/', icon: 'home', label: 'nav.home' },
  {
    path: '/assignments',
    icon: 'assignment',
    label: 'nav.assignments',
    description: 'nav.assignmentsDesc',
  },
  { path: '/reports', icon: 'insights', label: 'nav.reports', description: 'nav.reportsDesc' },
];
