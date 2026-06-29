import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';

import { LoginComponent } from './components/login/login.component';
import { RegisterComponent } from './components/register/register.component';
import { DashboardComponent } from './components/dashboard/dashboard.component';
import { DashboardLayoutComponent } from './components/layout/dashboard-layout/dashboard-layout.component';
import { AuthGuard } from './auth.guard';
import { AlertsPageComponent } from './Pages/alerts-page/alerts-page';
import { ScenarioSimulatorComponent } from './Pages/scenario-simulator/scenario-simulator.component';
import { DatasetViewerComponent } from './components/dataset-viewer/dataset-viewer.component';
import { UploadComponent } from './Pages/upload/upload.component';
import { AssistantComponent } from './Pages/assistant/assistant.component';

const routes: Routes = [
  // first page
  { path: '', redirectTo: 'login', pathMatch: 'full' },

  // public
  { path: 'login', component: LoginComponent },
  { path: 'register', component: RegisterComponent },


  // protected area
  {
    path: 'app',
    component: DashboardLayoutComponent,
    canActivate: [AuthGuard],
    canActivateChild: [AuthGuard],
    children: [
      { path: 'dashboard', component: DashboardComponent },
      { path: 'alerts', component: AlertsPageComponent },
      { path: 'scenario-simulator', component: ScenarioSimulatorComponent },
      { path: 'dataset', component: DatasetViewerComponent },

      { path: 'upload', component: UploadComponent },
      { path: 'assistant', component: AssistantComponent },

      { path: '', redirectTo: 'dashboard', pathMatch: 'full' }
    ]
  },

  // fallback
  { path: '**', redirectTo: 'login' }
];

@NgModule({
  imports: [RouterModule.forRoot(routes, { useHash: true })],
  exports: [RouterModule]
})
export class AppRoutingModule {}