import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    loadComponent: () => import('./pages/home/home.component').then(m => m.HomeComponent)
  },
  {
    path: 'comparison',
    loadComponent: () => import('./pages/comparison/comparison.component').then(m => m.ComparisonComponent)
  },
  {
    path: 'changesethistory',
    loadComponent: () => import('./pages/changeset-history/changeset-history.component').then(m => m.ChangesetHistoryComponent)
  },
  {
    path: 'mergecandidates',
    loadComponent: () => import('./pages/merge-candidates/merge-candidates.component').then(m => m.MergeCandidatesComponent)
  },
  {
    path: '**',
    redirectTo: ''
  }
];
