import { Routes } from '@angular/router';
import { authGuard, platformGuard } from './auth.guard';
import { LoginComponent } from './login.component';
import { DashboardComponent } from './dashboard.component';
import { PlatformComponent } from './platform.component';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
  { path: 'login', component: LoginComponent },
  { path: 'dashboard', component: DashboardComponent, canActivate: [authGuard] },
  { path: 'platform', component: PlatformComponent, canActivate: [authGuard, platformGuard] },
  { path: '**', redirectTo: 'dashboard' },
];
