import { Outlet, useParams, useNavigate } from "react-router-dom";
import { useEffect } from "react";
import { dashboardConfig } from "../config/dashboards";
import { AppSidebar } from "./AppSidebar";
import { Header } from "./Header";
import { Button } from "./ui/button";
import { SidebarInset, SidebarProvider, SidebarTrigger } from "./ui/sidebar";

export function Layout() {
  const navigate = useNavigate();
  const { dashboard } = useParams();

  const dashboards = Object.keys(dashboardConfig);
  const current = dashboard ?? "editor";

  useEffect(() => {
    // Ensure URL is valid
    if (current !== "editor" && !dashboardConfig[current]) {
      navigate("/app");
    }
  }, [current, navigate]);

  return (
    <SidebarProvider>
      <AppSidebar />
      <SidebarInset>
        <Header />
        <Outlet />
      </SidebarInset>
    </SidebarProvider>
  );
}
