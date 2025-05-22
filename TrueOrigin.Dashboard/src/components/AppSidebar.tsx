// src/components/Sidebar.tsx
import { useLocation, useSearchParams } from "react-router-dom";
import { dashboardConfig } from "../config/dashboards";
import {
  Sidebar,
  SidebarContent,
  SidebarGroup,
  SidebarHeader,
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
  SidebarMenuSub,
  SidebarMenuSubButton,
  SidebarMenuSubItem,
} from "./ui/sidebar";

export function AppSidebar() {
  const [searchParams] = useSearchParams();
  const currentVariant = searchParams.get("variant") ?? "";

  const location = useLocation();
  const current = location.pathname.split("/").pop();
  const isEditor = current === "editor";
  const isBrowser = current === "browser";

  return (
    <Sidebar>
      <SidebarHeader className="text-xl">
        <span className="text-xl font-semibold">True Origin</span>
      </SidebarHeader>

      <SidebarContent>
        <SidebarGroup>
          <SidebarMenu>
            <SidebarMenuItem key="browser">
              <SidebarMenuButton asChild isActive={isBrowser}>
                <a href="/app/browser">Browser</a>
              </SidebarMenuButton>
            </SidebarMenuItem>
            <SidebarMenuItem key="editor">
              <SidebarMenuButton asChild isActive={isEditor}>
                <a href="/app/editor">Editor</a>
              </SidebarMenuButton>
            </SidebarMenuItem>
            {Object.entries(dashboardConfig).map(([slug, dashboard]) => (
              <SidebarMenuItem key={dashboard.label}>
                <SidebarMenuButton
                  asChild
                  isActive={currentVariant === "" && slug === current}
                >
                  <a href={`/app/dashboard/${slug}`} className="font-medium">
                    {dashboard.label}
                  </a>
                </SidebarMenuButton>
                {dashboard.variants?.length ? (
                  <SidebarMenuSub>
                    {dashboard.variants.map((variant) => (
                      <SidebarMenuSubItem key={variant}>
                        <SidebarMenuSubButton
                          asChild
                          isActive={variant == currentVariant}
                        >
                          <a href={`/app/dashboard/${slug}?variant=${variant}`}>
                            {variant}
                          </a>
                        </SidebarMenuSubButton>
                      </SidebarMenuSubItem>
                    ))}
                  </SidebarMenuSub>
                ) : null}
              </SidebarMenuItem>
            ))}
          </SidebarMenu>
        </SidebarGroup>
      </SidebarContent>
    </Sidebar>
  );
}

export default AppSidebar;
