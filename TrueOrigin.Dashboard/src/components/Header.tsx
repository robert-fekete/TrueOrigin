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
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const { dashboard } = useParams();
  const currentVariant = searchParams.get("variant") ?? "";

  const current = dashboard ?? "editor";
  const isEditor = current === "editor";

  useEffect(() => {
    // Ensure URL is valid
    if (current !== "editor" && !dashboardConfig[current]) {
      navigate("/app");
    }
  }, [current, navigate]);

  return (
    <header className="flex sticky top-0 bg-background h-16 shrink-0 items-center gap-2 border-b px-4">
      <SidebarTrigger className="-ml-1" />
      <Separator orientation="vertical" className="mr-2 h-4" />
      <Breadcrumb>
        <BreadcrumbList>
          {isEditor ? (
            <BreadcrumbItem className="hidden md:block">
              <BreadcrumbPage>Editor</BreadcrumbPage>
            </BreadcrumbItem>
          ) : (
            <BreadcrumbItem className="hidden md:block">
              <BreadcrumbPage>Dashboard</BreadcrumbPage>
            </BreadcrumbItem>
          )}
          {!isEditor &&
            (currentVariant === "" ? (
              <>
                <BreadcrumbSeparator className="hidden md:block" />
                <BreadcrumbItem className="hidden md:block">
                  <BreadcrumbPage>
                    {dashboardConfig[current].label}
                  </BreadcrumbPage>
                </BreadcrumbItem>
              </>
            ) : (
              <>
                <BreadcrumbSeparator className="hidden md:block" />
                <BreadcrumbItem className="hidden md:block">
                  <BreadcrumbLink href={`/app/${current}`}>
                    {dashboardConfig[current].label}
                  </BreadcrumbLink>
                </BreadcrumbItem>
              </>
            ))}
          {currentVariant !== "" && (
            <>
              <BreadcrumbSeparator className="hidden md:block" />
              <BreadcrumbItem className="hidden md:block">
                <BreadcrumbPage>{currentVariant}</BreadcrumbPage>
              </BreadcrumbItem>
            </>
          )}
        </BreadcrumbList>
      </Breadcrumb>
    </header>
  );
}
