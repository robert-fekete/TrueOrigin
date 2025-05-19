// src/components/ui/SidebarNav.tsx
import { Link, useLocation } from "react-router-dom";
import { cn } from "../../lib/utils";

export interface SidebarNavItem {
  title: string;
  href: string;
  disabled?: boolean;
}

export interface SidebarNavProps {
  items: SidebarNavItem[];
}

export function SidebarNav({ items }: SidebarNavProps) {
  const { pathname, search } = useLocation();
  return (
    <nav className="space-y-1">
      {items.map((item) => {
        const isActive =
          pathname === item.href || search === item.href; // match path or ?variant=…
        return (
          <Link
            key={item.href}
            to={item.href}
            className={cn(
              "block rounded-md px-3 py-2 text-sm font-medium transition-colors",
              item.disabled
                ? "cursor-not-allowed opacity-50"
                : isActive
                ? "bg-accent text-accent-foreground"
                : "text-muted-foreground hover:bg-accent hover:text-accent-foreground"
            )}
            aria-disabled={item.disabled}
          >
            {item.title}
          </Link>
        );
      })}
    </nav>
  );
}

export default SidebarNav;
