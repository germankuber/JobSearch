import { createBrowserRouter } from "react-router-dom";
import { MainLayout } from "@/widgets/layout";
import { DashboardPage } from "@/pages/dashboard";
import { ConfigurationsPage } from "@/pages/configurations";
import { SelectProviderPage } from "@/pages/configurations/new";
import { LinkedinConfigPage } from "@/pages/configurations/new/linkedin";
import { LinkedinEditPage } from "@/pages/configurations/edit/linkedin";
import { ConfigurationQuestionsPage } from "@/pages/configurations/questions";
import { ConfigurationProcessesPage } from "@/pages/configurations/processes";
import { ProcessAppliedJobsPage } from "@/pages/processes/applied-jobs";
import { ProcessStreamPage } from "@/pages/processes/stream";

export const router = createBrowserRouter([
  {
    path: "/",
    element: <MainLayout />,
    children: [
      {
        index: true,
        element: <DashboardPage />,
      },
      {
        path: "configurations",
        element: <ConfigurationsPage />,
      },
      {
        path: "configurations/new",
        element: <SelectProviderPage />,
      },
      {
        path: "configurations/new/linkedin",
        element: <LinkedinConfigPage />,
      },
      {
        path: "configurations/:configurationId/edit",
        element: <LinkedinEditPage />,
      },
      {
        path: "configurations/:configurationId/questions",
        element: <ConfigurationQuestionsPage />,
      },
      {
        path: "configurations/:configurationId/processes",
        element: <ConfigurationProcessesPage />,
      },
      {
        path: "processes/:processId/applied-jobs",
        element: <ProcessAppliedJobsPage />,
      },
      {
        path: "processes/:processId/stream",
        element: <ProcessStreamPage />,
      },
    ],
  },
]);
