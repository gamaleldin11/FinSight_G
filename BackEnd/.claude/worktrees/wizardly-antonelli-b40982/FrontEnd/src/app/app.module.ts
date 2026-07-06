import { NgModule } from "@angular/core";
import { BrowserModule } from "@angular/platform-browser";
import { HttpClientModule, HTTP_INTERCEPTORS } from "@angular/common/http";
import { FormsModule, ReactiveFormsModule } from "@angular/forms";

import { AppRoutingModule } from "./app-routing.module";
import { AppComponent } from "./app.component";

import { LoginComponent } from "./components/login/login.component";
import { RegisterComponent } from "./components/register/register.component";
import { DashboardComponent } from "./Pages/dashboard/dashboard.component";
import { CashFlowChartComponent } from "./components/cash-flow-chart/cash-flow-chart.component";
import { CfoExplanationComponent } from "./components/cfo-explanation/cfo-explanation.component";
import { AuthInterceptor } from "./auth.interceptor";

import { DashboardLayoutComponent } from "./components/layout/dashboard-layout/dashboard-layout.component";
import { SidebarComponent } from "./components/sidebar/sidebar";
import { HeaderComponent } from "./components/header/header";

import { AlertsPageComponent } from "./Pages/alerts-page/alerts-page";
import { ScenarioSimulatorComponent } from "./Pages/scenario-simulator/scenario-simulator.component";
import { ScenarioComparisonChartComponent } from "./components/scenario-comparison-chart/scenario-comparison-chart.component";
import { NotificationOverlayComponent } from "./components/notification-overlay/notification-overlay.component";
import { DatasetViewerComponent } from "./components/dataset-viewer/dataset-viewer.component";
import { UploadComponent } from "./Pages/upload/upload.component";
import { AssistantComponent } from "./Pages/assistant/assistant.component";
import { InvoicesComponent } from "./Pages/invoices/invoices.component";

import { ScenarioListComponent } from "./Pages/scenario-simulator/scenario-list/scenario-list.component";
import { ScenarioBuilderComponent } from "./Pages/scenario-simulator/scenario-builder/scenario-builder.component";
import { HireFormComponent } from "./Pages/scenario-simulator/hire-form/hire-form.component";
import { InvestorFormComponent } from "./Pages/scenario-simulator/investor-form/investor-form.component";
import { EventFormComponent } from "./Pages/scenario-simulator/event-form/event-form.component";
import { ScenarioResultsComponent } from "./Pages/scenario-simulator/scenario-results/scenario-results.component";
import { InvestorComparisonComponent } from "./Pages/scenario-simulator/investor-comparison/investor-comparison.component";
// standalone components
import { AlertListComponent } from "./components/alerts-list/alerts-list.component";
import { AlertCardComponent } from "./components/alert-card/alert-card.component";
import { ChatWidgetComponent } from "./components/chat-widget/chat-widget.component";
import { AdminDashboardComponent } from "./components/admin-dashboard/admin-dashboard";
import { CompaniesComponent } from "./components/company/company";
import { UsersComponent } from "./components/user/user";
import { GoogleRegisterComponent } from "./components/google-register/google-register.component";
import { SupportComponent } from "./components/support/support.component";

@NgModule({
  declarations: [
    AppComponent,
    LoginComponent,
    RegisterComponent,
    DashboardComponent,
    CashFlowChartComponent,
    CfoExplanationComponent,
    DashboardLayoutComponent,
    SidebarComponent,
    HeaderComponent,
    AlertsPageComponent,
    ScenarioSimulatorComponent,
    ScenarioComparisonChartComponent,
    NotificationOverlayComponent,
    DatasetViewerComponent,
    UploadComponent,
    AssistantComponent,
    InvoicesComponent,
    ScenarioListComponent,
    ScenarioBuilderComponent,
    HireFormComponent,
    InvestorFormComponent,
    EventFormComponent,
    ScenarioResultsComponent,
    InvestorComparisonComponent,
    AdminDashboardComponent,
    CompaniesComponent,
    UsersComponent
  ],
  imports: [
    BrowserModule,
    HttpClientModule,
    FormsModule,
    ReactiveFormsModule,
    AppRoutingModule,

    // standalone components go here
    AlertListComponent,
    AlertCardComponent,
    ChatWidgetComponent,
    GoogleRegisterComponent,
    SupportComponent,
  ],
  providers: [
    {
      provide: HTTP_INTERCEPTORS,
      useClass: AuthInterceptor,
      multi: true,
    },
  ],
  bootstrap: [AppComponent],
})
export class AppModule {}
