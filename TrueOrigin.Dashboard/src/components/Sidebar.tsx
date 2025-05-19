// src/components/Sidebar.tsx
import { useParams, useSearchParams } from "react-router-dom";
import { dashboardConfig } from "../config/dashboards";
import SidebarNav, { SidebarNavItem } from "../components/ui/SidebarNav";

export function Sidebar() {
  const { dashboard } = useParams();
  const [searchParams] = useSearchParams();
  const variant = searchParams.get("variant") ?? "";

  const cfg = dashboardConfig[dashboard ?? ""];
  const items: SidebarNavItem[] = (cfg?.variants ?? []).map((v) => ({
    title: v,
    href: `?variant=${v}`,
  }));

  return (
    <aside className="w-[220px] border-r bg-background p-4">
      <h2 className="mb-2 text-sm font-semibold text-muted-foreground">
        Variants
      </h2>
      {items.length > 0 ? (
        <SidebarNav items={items} />
      ) : (
        <span className="text-sm text-muted-foreground">No variants</span>
      )}
    </aside>
  );
}

export default Sidebar;
