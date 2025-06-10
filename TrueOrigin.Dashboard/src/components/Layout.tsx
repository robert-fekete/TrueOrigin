import { Outlet, useParams, useNavigate } from "react-router-dom";
import { useEffect } from "react";
import { dashboardConfig } from "../config/dashboards";
import { AppSidebar } from "./AppSidebar";
import { Header } from "./Header";
import { Button } from "./ui/button";
import { SidebarInset, SidebarProvider, SidebarTrigger } from "./ui/sidebar";
import { Toaster } from "./ui/sonner";

export function Layout() {
  return (
    <SidebarProvider>
      <AppSidebar />
      <SidebarInset>
        <Toaster />
        <Header />
        <Outlet />
      </SidebarInset>
    </SidebarProvider>
  );
}
