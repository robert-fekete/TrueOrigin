import { Outlet, useParams, useNavigate } from "react-router-dom";
import { useEffect } from "react";
import { dashboardConfig } from "../config/dashboards";
import { AppSidebar } from "./AppSidebar";
import { Header } from "./Header";
import { Button } from "./ui/button";
import { SidebarInset, SidebarProvider, SidebarTrigger } from "./ui/sidebar";
import {
  Breadcrumb,
  BreadcrumbItem,
  BreadcrumbLink,
  BreadcrumbList,
  BreadcrumbPage,
  BreadcrumbSeparator,
} from "@/components/ui/breadcrumb";
import { Separator } from "./ui/separator";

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
    <SidebarProvider
    // style={{
    //   "--sidebar-width": "20rem",
    //   "--sidebar-width-mobile": "20rem",
    // }}
    >
      <AppSidebar />

      <SidebarInset>
        <header className="flex sticky top-0 bg-background h-16 shrink-0 items-center gap-2 border-b px-4">
          <SidebarTrigger className="-ml-1" />
          <Separator orientation="vertical" className="mr-2 h-4" />
          <Breadcrumb>
            <BreadcrumbList>
              <BreadcrumbItem className="hidden md:block">
                <BreadcrumbLink href="#">
                  Building Your Application
                </BreadcrumbLink>
              </BreadcrumbItem>
              <BreadcrumbSeparator className="hidden md:block" />
              <BreadcrumbItem>
                <BreadcrumbPage>Data Fetching</BreadcrumbPage>
              </BreadcrumbItem>
            </BreadcrumbList>
          </Breadcrumb>
        </header>
        <Outlet />
      </SidebarInset>
    </SidebarProvider>
  );
}
