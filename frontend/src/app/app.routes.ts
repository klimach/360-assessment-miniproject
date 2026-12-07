import { Routes } from '@angular/router';
import { adminGuard, authGuard, guestGuard } from './core/auth/guards';
import { Shell } from './core/layout/shell';

export const routes: Routes = [
  {
    path: 'login',
    title: 'login.title',
    canActivate: [guestGuard],
    loadComponent: () => import('./pages/login/login').then((m) => m.Login),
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
        loadComponent: () => import('./pages/home/home').then((m) => m.Home),
      },
      {
        path: 'assignments',
        title: 'nav.assignments',
        loadComponent: () =>
          import('./pages/assignments/my-assignments').then((m) => m.MyAssignments),
      },
      {
        path: 'assignments/:id',
        title: 'nav.assignments',
        loadComponent: () =>
          import('./pages/assignments/questionnaire').then((m) => m.Questionnaire),
      },
      {
        path: 'reports',
        title: 'nav.reports',
        loadComponent: () => import('./pages/reports/my-reports').then((m) => m.MyReports),
      },
      {
        path: 'reports/:cycleId',
        title: 'nav.reports',
        loadComponent: () => import('./pages/reports/my-report').then((m) => m.MyReport),
      },
      {
        path: 'admin',
        canActivate: [adminGuard],
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'cycles' },
          {
            path: 'cycles',
            title: 'nav.cycles',
            loadComponent: () => import('./pages/admin/cycles').then((m) => m.Cycles),
          },
          {
            path: 'cycles/:id',
            title: 'nav.cycles',
            loadComponent: () => import('./pages/admin/cycle-details').then((m) => m.CycleDetails),
          },
          {
            path: 'cycles/:id/reports/:employeeId',
            title: 'nav.reports',
            loadComponent: () =>
              import('./pages/admin/employee-report').then((m) => m.EmployeeReport),
          },
          {
            path: 'employees',
            title: 'nav.employees',
            loadComponent: () => import('./pages/admin/employees').then((m) => m.Employees),
          },
          {
            path: 'competencies',
            title: 'nav.competencies',
            loadComponent: () => import('./pages/admin/competencies').then((m) => m.Competencies),
          },
          {
            path: 'templates',
            title: 'nav.templates',
            loadComponent: () => import('./pages/admin/templates').then((m) => m.Templates),
          },
          {
            path: 'templates/:id',
            title: 'nav.templates',
            loadComponent: () =>
              import('./pages/admin/template-details').then((m) => m.TemplateDetails),
          },
        ],
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
