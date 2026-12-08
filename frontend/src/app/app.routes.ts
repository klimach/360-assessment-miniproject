import { Routes } from '@angular/router';
import { adminGuard, authGuard, guestGuard } from './core/auth/guards';
import { Shell } from './core/layout/shell';

export const routes: Routes = [
  {
    path: 'login',
    title: 'login.title',
    canActivate: [guestGuard],
    loadComponent: () => import('./features/auth/login').then((m) => m.Login),
  },
  {
    path: '',
    component: Shell,
    canActivate: [authGuard],
    canActivateChild: [authGuard],
    children: [
      {
        path: '',
        pathMatch: 'full',
        title: 'nav.home',
        loadComponent: () => import('./features/home/home').then((m) => m.Home),
      },
      {
        path: 'assignments',
        title: 'nav.assignments',
        loadComponent: () =>
          import('./features/assignments/my-assignments').then((m) => m.MyAssignments),
      },
      {
        path: 'assignments/:id',
        title: 'nav.assignments',
        loadComponent: () =>
          import('./features/assignments/questionnaire').then((m) => m.Questionnaire),
      },
      {
        path: 'reports',
        title: 'nav.reports',
        loadComponent: () => import('./features/reports/my-reports').then((m) => m.MyReports),
      },
      {
        path: 'reports/:cycleId',
        title: 'nav.reports',
        loadComponent: () => import('./features/reports/my-report').then((m) => m.MyReport),
      },
      {
        path: 'admin',
        canActivate: [adminGuard],
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'cycles' },
          {
            path: 'cycles',
            title: 'nav.cycles',
            loadComponent: () => import('./features/cycles/cycles').then((m) => m.Cycles),
          },
          {
            path: 'cycles/:id',
            title: 'nav.cycles',
            loadComponent: () =>
              import('./features/cycles/cycle-details').then((m) => m.CycleDetails),
          },
          {
            path: 'cycles/:id/reports/:employeeId',
            title: 'nav.reports',
            loadComponent: () =>
              import('./features/cycles/employee-report').then((m) => m.EmployeeReport),
          },
          {
            path: 'employees',
            title: 'nav.employees',
            loadComponent: () => import('./features/employees/employees').then((m) => m.Employees),
          },
          {
            path: 'competencies',
            title: 'nav.competencies',
            loadComponent: () =>
              import('./features/competencies/competencies').then((m) => m.Competencies),
          },
          {
            path: 'templates',
            title: 'nav.templates',
            loadComponent: () => import('./features/templates/templates').then((m) => m.Templates),
          },
          {
            path: 'templates/:id',
            title: 'nav.templates',
            loadComponent: () =>
              import('./features/templates/template-details').then((m) => m.TemplateDetails),
          },
        ],
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
