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
  {
    path: '/admin/cycles',
    icon: 'autorenew',
    label: 'nav.cycles',
    description: 'nav.cyclesDesc',
    admin: true,
  },
  {
    path: '/admin/employees',
    icon: 'group',
    label: 'nav.employees',
    description: 'nav.employeesDesc',
    admin: true,
  },
  {
    path: '/admin/competencies',
    icon: 'workspace_premium',
    label: 'nav.competencies',
    description: 'nav.competenciesDesc',
    admin: true,
  },
  {
    path: '/admin/templates',
    icon: 'quiz',
    label: 'nav.templates',
    description: 'nav.templatesDesc',
    admin: true,
  },
];
