import { NavLink, useLocation } from "react-router-dom";
import { Settings, Home, Briefcase, Lock, Rss, Users, Send, Sparkles } from "lucide-react";
import {
  Sidebar,
  SidebarContent,
  SidebarGroup,
  SidebarGroupContent,
  SidebarGroupLabel,
  SidebarHeader,
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
  SidebarRail,
} from "@/shared/ui";
import { useResume } from "@/shared/contexts";

interface NavItem {
  to: string;
  icon: React.ComponentType<{ className?: string }>;
  label: string;
  requiresResume?: boolean;
}

const navItems: NavItem[] = [
  { to: "/", icon: Home, label: "Dashboard" },
  { to: "/job-applications", icon: Briefcase, label: "Aplicaciones", requiresResume: true },
  { to: "/feeds", icon: Rss, label: "Feeds", requiresResume: true },
  { to: "/linkedin-publish", icon: Send, label: "Publicar", requiresResume: true },
  { to: "/interactions", icon: Users, label: "Interacciones", requiresResume: true },
  { to: "/ats-analysis", icon: Sparkles, label: "Análisis ATS" },
  { to: "/settings", icon: Settings, label: "Settings" },
];

export function AppSidebar() {
  const location = useLocation();
  const { hasResume, isLoading } = useResume();

  return (
    <Sidebar collapsible="icon">
      <SidebarHeader>
        <div className="flex items-center gap-2 px-2 py-2">
          <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-primary">
            <Briefcase className="h-4 w-4 text-primary-foreground" />
          </div>
          <span className="text-lg font-semibold truncate group-data-[collapsible=icon]:hidden">
            JobSearch
          </span>
        </div>
      </SidebarHeader>

      <SidebarContent>
        <SidebarGroup>
          <SidebarGroupLabel>Navegación</SidebarGroupLabel>
          <SidebarGroupContent>
            <SidebarMenu>
              {navItems.map((item) => {
                const isDisabled = item.requiresResume && !hasResume && !isLoading;

                return (
                  <SidebarMenuItem key={item.to}>
                    {isDisabled ? (
                      <SidebarMenuButton
                        disabled
                        tooltip={`${item.label} (Sube tu CV primero)`}
                        className="cursor-not-allowed opacity-50"
                      >
                        <Lock className="h-4 w-4" />
                        <span>{item.label}</span>
                      </SidebarMenuButton>
                    ) : (
                      <SidebarMenuButton
                        asChild
                        isActive={location.pathname === item.to || location.pathname.startsWith(item.to + "/")}
                        tooltip={item.label}
                      >
                        <NavLink to={item.to}>
                          <item.icon />
                          <span>{item.label}</span>
                        </NavLink>
                      </SidebarMenuButton>
                    )}
                  </SidebarMenuItem>
                );
              })}
            </SidebarMenu>
          </SidebarGroupContent>
        </SidebarGroup>
      </SidebarContent>

      <SidebarRail />
    </Sidebar>
  );
}
