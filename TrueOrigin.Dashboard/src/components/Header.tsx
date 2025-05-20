import { Link, useLocation } from "react-router-dom";
import { dashboardConfig } from "../config/dashboards";
import { cn } from "../lib/utils";
import { SidebarTrigger } from "./ui/sidebar";

export function Header() {
  const location = useLocation();
  const current = location.pathname.split("/").pop();

  return (
    <div className="flex items-center justify-between px-4 py-2 border-b bg-background sticky top-0 z-10">
      <SidebarTrigger />
      <nav className="flex gap-4">
        <Link
          to="/app"
          className={cn(
            "text-sm font-medium",
            current === "app" && "underline underline-offset-4"
          )}
        >
          Editor
        </Link>
        {Object.entries(dashboardConfig).map(([slug, { label }]) => (
          <Link
            key={slug}
            to={`/app/${slug}`}
            className={cn(
              "text-sm font-medium",
              current === slug && "underline underline-offset-4"
            )}
          >
            {label}
          </Link>
        ))}
      </nav>
    </div>
  );
}
