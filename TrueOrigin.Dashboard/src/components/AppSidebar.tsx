// src/components/Sidebar.tsx
import { useParams, useSearchParams } from "react-router-dom";
import { dashboardConfig } from "../config/dashboards";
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
} from "./ui/sidebar";

export function AppSidebar() {
  const { dashboard } = useParams();
  const [searchParams] = useSearchParams();
  const variant = searchParams.get("variant") ?? "";

  const cfg = dashboardConfig[dashboard ?? ""];
  const items = (cfg?.variants ?? []).map((v) => (
    <SidebarMenuItem key={v.title}>
      <SidebarMenuButton asChild>
        <a href={`?variant=${v.url}`}>
          <span className="text-lg">{v.title}</span>
        </a>
      </SidebarMenuButton>
    </SidebarMenuItem>
  ));
  return (
    <Sidebar>
      <SidebarHeader className="text-xl">
        <span className="text-xl font-semibold">True Origin</span>
      </SidebarHeader>
      <SidebarContent>
        <SidebarGroup>
          <SidebarGroupLabel className="text-lg">Application</SidebarGroupLabel>
          <SidebarGroupContent>
            <SidebarMenu>
              {items.length > 0 ? (
                items
              ) : (
                <SidebarMenuItem>No variants</SidebarMenuItem>
              )}
            </SidebarMenu>
          </SidebarGroupContent>
        </SidebarGroup>
      </SidebarContent>
    </Sidebar>
  );
}

export default AppSidebar;
