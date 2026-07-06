import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';

import { LoginComponent } from './components/login/login.component';
import { RegisterComponent } from './components/register/register.component';
import { DashboardComponent } from './Pages/dashboard/dashboard.component';
import { DashboardLayoutComponent } from './components/layout/dashboard-layout/dashboard-layout.component';
import { AuthGuard } from './auth.guard';
import { AlertsPageComponent } from './Pages/alerts-page/alerts-page';
import { ScenarioSimulatorComponent } from './Pages/scenario-simulator/scenario-simulator.component';
import { ScenarioListComponent } from './Pages/scenario-simulator/scenario-list/scenario-list.component';
import { ScenarioBuilderComponent } from './Pages/scenario-simulator/scenario-builder/scenario-builder.component';
import { ScenarioResultsComponent } from './Pages/scenario-simulator/scenario-results/scenario-results.component';
import { InvestorComparisonComponent } from './Pages/scenario-simulator/investor-comparison/investor-comparison.component';
import { DatasetViewerComponent } from './components/dataset-viewer/dataset-viewer.component';
import { UploadComponent } from './Pages/upload/upload.component';
import { AssistantComponent } from './Pages/assistant/assistant.component';
import { InvoicesComponent } from './Pages/invoices/invoices.component';
import { AdminDashboardComponent } from './components/admin-dashboard/admin-dashboard';
import { CompaniesComponent } from './components/company/company';
import { UsersComponent } from './components/user/user';
import { GoogleRegisterComponent } from './components/google-register/google-register.component';
import { SupportComponent } from './components/support/support.component';
import { AdminSupportComponent } from './components/admin-support/admin-support.component';

const routes: Routes = [
  // first page
  { path: '', redirectTo: 'app', pathMatch: 'full' , canActivate: [AuthGuard]},

  // public
  { path: 'login', component: LoginComponent },
  { path: 'register', component: RegisterComponent },
  { path: 'google-register', component: GoogleRegisterComponent },


  // protected area
  {
    path: 'app',
    component: DashboardLayoutComponent,
    canActivate: [AuthGuard],
    canActivateChild: [AuthGuard],
    children: [
      { path:'admin-dashboard', component:AdminDashboardComponent},
      { path:'companies', component:CompaniesComponent},
      { path:'users', component:UsersComponent},
      { path: 'dashboard', component: DashboardComponent },
      { path: 'alerts', component: AlertsPageComponent },
      { path: 'scenario-simulator', redirectTo: 'scenarios', pathMatch: 'full' },
      { path: 'scenarios', component: ScenarioListComponent },
      { path: 'scenarios/new', component: ScenarioBuilderComponent },
      { path: 'scenarios/:id/results', component: ScenarioResultsComponent },
      { path: 'scenarios/:id/compare', component: InvestorComparisonComponent },
      { path: 'dataset', component: DatasetViewerComponent },
      { path: 'upload', component: UploadComponent },
      { path: 'assistant', component: AssistantComponent },
      { path: 'invoices', component: InvoicesComponent },
      { path: 'support', component: SupportComponent },
      { path: 'admin-support', component: AdminSupportComponent },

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