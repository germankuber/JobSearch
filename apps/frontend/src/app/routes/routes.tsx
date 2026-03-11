import { createBrowserRouter } from "react-router-dom";
import { MainLayout } from "@/widgets/layout";
import { DashboardPage } from "@/pages/dashboard";
import { ConfigurationsPage } from "@/pages/configurations";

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
    ],
  },
]);
