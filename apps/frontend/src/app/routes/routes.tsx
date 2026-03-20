import { createBrowserRouter, Navigate } from "react-router-dom";
import { MainLayout } from "@/widgets/layout";
import { DashboardPage } from "@/pages/dashboard";
import { JobApplicationsPage } from "@/pages/job-applications";
import { FeedsPage } from "@/pages/feeds";
import { SelectProviderPage } from "@/pages/configurations/new";
import { SelectFeedProviderPage } from "@/pages/configurations/new/feeds";
import { LinkedinConfigPage } from "@/pages/configurations/new/linkedin";
import { LinkedinFeedConfigPage } from "@/pages/configurations/new/linkedin-feed";
import { RemoteYeahConfigPage } from "@/pages/configurations/new/remoteyeah";
import { TwitterFeedConfigPage } from "@/pages/configurations/new/twitter-feed";
import { JobAlertsConfigPage } from "@/pages/configurations/new/job-alerts";
import { ConfigurationEditRedirect } from "@/pages/configurations/edit";
import { LinkedinEditPage } from "@/pages/configurations/edit/linkedin";
import { LinkedinFeedEditPage } from "@/pages/configurations/edit/linkedin-feed";
import { RemoteYeahEditPage } from "@/pages/configurations/edit/remoteyeah";
import { TwitterFeedEditPage } from "@/pages/configurations/edit/twitter-feed";
import { ConfigurationQuestionsPage } from "@/pages/configurations/questions";
import { ConfigurationProcessesRedirect } from "@/pages/configurations/processes-redirect";
import { ConfigurationProcessesPage } from "@/pages/configurations/processes";
import { ConfigurationFeedProcessesPage } from "@/pages/configurations/feed-processes";
import { ProcessAppliedJobsPage } from "@/pages/processes/applied-jobs";
import { AppliedJobDetailPage } from "@/pages/applied-jobs";
import { ProcessFeedActionsPage } from "@/pages/processes/feed-actions";
import { ConfigurationActionsPage } from "@/pages/configurations/linkedin-feed/actions";
import { ProcessStreamPage } from "@/pages/processes/stream";
import { ProcessStreamFeedPage } from "@/pages/processes/stream-feed";
import { SettingsPage } from "@/pages/settings";
import { FuzzyTestPage } from "@/pages/fuzzy-test";
import { InteractionsPage } from "@/pages/interactions";
import { LinkedInPublishPage } from "@/pages/linkedin-publish";
import { LinkedInPublishNewPage } from "@/pages/linkedin-publish/new";
import { LinkedInPublishEditPage } from "@/pages/linkedin-publish/edit";
import { LinkedInPublishDetailPage } from "@/pages/linkedin-publish/detail";
import { JobAlertsPage } from "@/pages/job-alerts";
import { JobAlertEditPage } from "@/pages/job-alerts/edit";
import { JobOffersPage } from "@/pages/job-offers";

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
        path: "job-applications",
        element: <JobApplicationsPage />,
      },
      {
        path: "feeds",
        element: <FeedsPage />,
      },
      {
        path: "interactions",
        element: <InteractionsPage />,
      },
      {
        path: "job-alerts",
        element: <JobAlertsPage />,
      },
      {
        path: "job-alerts/:id/edit",
        element: <JobAlertEditPage />,
      },
      {
        path: "job-offers",
        element: <JobOffersPage />,
      },
      {
        path: "configurations",
        element: <Navigate to="/job-applications" replace />,
      },
      {
        path: "configurations/new",
        element: <SelectProviderPage />,
      },
      {
        path: "configurations/new/feeds",
        element: <SelectFeedProviderPage />,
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
        path: "configurations/new/remoteyeah",
        element: <RemoteYeahConfigPage />,
      },
      {
        path: "configurations/new/twitter-feed",
        element: <TwitterFeedConfigPage />,
      },
      {
        path: "configurations/new/job-alerts",
        element: <JobAlertsConfigPage />,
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
        path: "configurations/:configurationId/edit/remoteyeah",
        element: <RemoteYeahEditPage />,
      },
      {
        path: "configurations/:configurationId/edit/twitter-feed",
        element: <TwitterFeedEditPage />,
      },
      {
        path: "configurations/:configurationId/questions",
        element: <ConfigurationQuestionsPage />,
      },
      {
        path: "configurations/:configurationId/processes",
        element: <ConfigurationProcessesRedirect />,
      },
      {
        path: "configurations/:configurationId/processes/linkedin",
        element: <ConfigurationProcessesPage />,
      },
      {
        path: "configurations/:configurationId/processes/linkedin-feed",
        element: <ConfigurationFeedProcessesPage />,
      },
      {
        path: "configurations/:configurationId/actions",
        element: <ConfigurationActionsPage />,
      },
      {
        path: "configurations/:configurationId/processes/remoteyeah",
        element: <ConfigurationProcessesPage />,
      },
      {
        path: "processes/:processId/applied-jobs",
        element: <ProcessAppliedJobsPage />,
      },
      {
        path: "processes/:processId/feed-actions",
        element: <ProcessFeedActionsPage />,
      },
      {
        path: "processes/:processId/stream",
        element: <ProcessStreamPage />,
      },
      {
        path: "processes/:processId/stream-feed",
        element: <ProcessStreamFeedPage />,
      },
      {
        path: "settings",
        element: <SettingsPage />,
      },
      {
        path: "applied-jobs/:appliedJobId",
        element: <AppliedJobDetailPage />,
      },
      {
        path: "fuzzy-test",
        element: <FuzzyTestPage />,
      },
      {
        path: "linkedin-publish",
        element: <LinkedInPublishPage />,
      },
      {
        path: "linkedin-publish/new",
        element: <LinkedInPublishNewPage />,
      },
      {
        path: "linkedin-publish/:id",
        element: <LinkedInPublishDetailPage />,
      },
      {
        path: "linkedin-publish/:id/edit",
        element: <LinkedInPublishEditPage />,
      },
    ],
  },
]);
