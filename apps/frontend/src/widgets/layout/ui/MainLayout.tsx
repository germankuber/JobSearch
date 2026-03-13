import { Outlet } from "react-router-dom";
import { SidebarProvider, SidebarInset, SidebarTrigger, ThemeToggle } from "@/shared/ui";
import { AppSidebar } from "@/widgets/sidebar";
import { Separator } from "@/shared/ui";
import { ResumeProvider } from "@/shared/contexts";

export function MainLayout() {
  return (
    <ResumeProvider>
      <SidebarProvider>
        <AppSidebar />
        <SidebarInset>
          <header className="flex h-16 shrink-0 items-center gap-2 border-b px-4">
            <SidebarTrigger className="-ml-1" />
            <Separator orientation="vertical" className="mr-2 h-4" />
            <span className="text-sm text-muted-foreground">JobSearch</span>
            <div className="ml-auto">
              <ThemeToggle />
            </div>
          </header>
          <main className="flex-1 p-6">
            <Outlet />
          </main>
        </SidebarInset>
      </SidebarProvider>
    </ResumeProvider>
  );
}
