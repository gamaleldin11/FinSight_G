import { NgModule } from "@angular/core";
import { BrowserModule } from "@angular/platform-browser";
import { HttpClientModule, HTTP_INTERCEPTORS } from "@angular/common/http";
import { FormsModule, ReactiveFormsModule } from "@angular/forms";

import { AppRoutingModule } from "./app-routing.module";
import { AppComponent } from "./app.component";

import { LoginComponent } from "./components/login/login.component";
import { RegisterComponent } from "./components/register/register.component";
import { DashboardComponent } from "./components/dashboard/dashboard.component";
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
// standalone components
import { AlertListComponent } from "./components/alerts-list/alerts-list.component";
import { AlertCardComponent } from "./components/alert-card/alert-card.component";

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
    AssistantComponent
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
