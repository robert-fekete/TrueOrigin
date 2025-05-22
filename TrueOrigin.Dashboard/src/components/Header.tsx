import {
  useLocation,
  useNavigate,
  useParams,
  useSearchParams,
} from "react-router-dom";
import { dashboardConfig } from "../config/dashboards";
import { SidebarTrigger } from "./ui/sidebar";
import {
  Breadcrumb,
  BreadcrumbItem,
  BreadcrumbLink,
  BreadcrumbList,
  BreadcrumbPage,
  BreadcrumbSeparator,
} from "@/components/ui/breadcrumb";
import { Separator } from "./ui/separator";
import { useEffect } from "react";

export function Header() {
  const [searchParams] = useSearchParams();
  const { dashboard } = useParams();
  const location = useLocation();
  const pathNames = location.pathname.split("/").filter(Boolean);

  const currentVariant = searchParams.get("variant") ?? "";

  console.log(dashboard);
  const isDashboard = !!dashboard;
  console.log(isDashboard);
  const current = dashboard ?? "browser";
  // console.log("Current " + current);
  // const isEditor = current === "editor";

  const breadcrumbList = getBreadcrumbs(
    isDashboard,
    currentVariant,
    pathNames[pathNames.length - 1]
  );

  return (
    <header className="flex sticky top-0 bg-background h-16 shrink-0 items-center gap-2 border-b px-4">
      <SidebarTrigger className="-ml-1" />
      <Separator orientation="vertical" className="mr-2 h-4" />
      <Breadcrumb>{breadcrumbList}</Breadcrumb>
    </header>
  );

  function getBreadcrumbs(
    isDashboard: boolean,
    currentVariant: string,
    lastSegment: string
  ) {
    if (isDashboard) {
      if (!currentVariant) {
        return (
          <BreadcrumbList>
            <BreadcrumbItem className="hidden md:block">
              <BreadcrumbPage>Dashboard</BreadcrumbPage>
            </BreadcrumbItem>
            <BreadcrumbSeparator className="hidden md:block" />
            <BreadcrumbItem className="hidden md:block">
              <BreadcrumbPage>{dashboardConfig[current].label}</BreadcrumbPage>
            </BreadcrumbItem>
          </BreadcrumbList>
        );
      } else {
        return (
          <BreadcrumbList>
            <BreadcrumbItem className="hidden md:block">
              <BreadcrumbPage>Dashboard</BreadcrumbPage>
            </BreadcrumbItem>
            <BreadcrumbSeparator className="hidden md:block" />
            <BreadcrumbItem className="hidden md:block">
              <BreadcrumbLink href={`/app/dashboard/${current}`}>
                {dashboardConfig[current].label}
              </BreadcrumbLink>
            </BreadcrumbItem>
            <BreadcrumbSeparator className="hidden md:block" />
            <BreadcrumbItem className="hidden md:block">
              <BreadcrumbPage>{currentVariant}</BreadcrumbPage>
            </BreadcrumbItem>
          </BreadcrumbList>
        );
      }
    } else {
      if (lastSegment === "editor") {
        return (
          <BreadcrumbItem className="hidden md:block">
            <BreadcrumbPage>Editor</BreadcrumbPage>
          </BreadcrumbItem>
        );
      } else if (lastSegment === "browser") {
        return (
          <BreadcrumbItem className="hidden md:block">
            <BreadcrumbPage>Browser</BreadcrumbPage>
          </BreadcrumbItem>
        );
      }
    }
  }
}
