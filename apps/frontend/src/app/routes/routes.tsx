import { createBrowserRouter } from "react-router-dom";
import { MainLayout } from "@/widgets/layout";
import { DashboardPage } from "@/pages/dashboard";
import { ConfigurationsPage } from "@/pages/configurations";
import { SelectProviderPage } from "@/pages/configurations/new";
import { LinkedinConfigPage } from "@/pages/configurations/new/linkedin";
import { LinkedinFeedConfigPage } from "@/pages/configurations/new/linkedin-feed";
import { ConfigurationEditRedirect } from "@/pages/configurations/edit";
import { LinkedinEditPage } from "@/pages/configurations/edit/linkedin";
import { LinkedinFeedEditPage } from "@/pages/configurations/edit/linkedin-feed";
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
        path: "configurations/new/linkedin-feed",
        element: <LinkedinFeedConfigPage />,
      },
      {
        path: "configurations/:configurationId/edit",
        element: <ConfigurationEditRedirect />,
      },
      {
        path: "configurations/:configurationId/edit/linkedin",
        element: <LinkedinEditPage />,
      },
      {
        path: "configurations/:configurationId/edit/linkedin-feed",
        element: <LinkedinFeedEditPage />,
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
