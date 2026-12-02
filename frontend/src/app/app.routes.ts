import { Routes } from '@angular/router';
import { authGuard, guestGuard } from './core/guards';

// Every page is lazy-loaded: its code is only downloaded when the user first visits the route.
export const routes: Routes = [
  {
    path: 'login',
    canActivate: [guestGuard],
    data: { mode: 'login' },
    loadComponent: () => import('./pages/auth/auth-page').then((m) => m.AuthPage),
  },
  {
    path: 'register',
    canActivate: [guestGuard],
    data: { mode: 'register' },
    loadComponent: () => import('./pages/auth/auth-page').then((m) => m.AuthPage),
  },
  {
    path: '',
    pathMatch: 'full',
    canActivate: [authGuard],
    loadComponent: () => import('./pages/start/start-page').then((m) => m.StartPage),
  },
  {
    path: 'resume',
    canActivate: [authGuard],
    loadComponent: () => import('./pages/resume/resume-page').then((m) => m.ResumePage),
  },
  {
    path: 'profile',
    canActivate: [authGuard],
    loadComponent: () => import('./pages/profile/profile-page').then((m) => m.ProfilePage),
  },
  {
    path: 'interview/:id',
    canActivate: [authGuard],
    loadComponent: () => import('./pages/interview/interview-page').then((m) => m.InterviewPage),
  },
  {
    path: 'dashboard',
    canActivate: [authGuard],
    loadComponent: () => import('./pages/dashboard/dashboard-page').then((m) => m.DashboardPage),
  },
  { path: '**', redirectTo: '' },
];
