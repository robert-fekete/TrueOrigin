// src/components/ui/sidebar.tsx
import * as React from "react";
import { Link, useLocation } from "react-router-dom";
import { cn } from "../../lib/utils";

interface SidebarProps { children: React.ReactNode; }
export function Sidebar({ children }: SidebarProps) {
  return (
    <div className="flex flex-col w-60 bg-background border-r">
      {children}
    </div>
  );
}

interface SidebarContentProps { children: React.ReactNode; }
export function SidebarContent({ children }: SidebarContentProps) {
  return (
    <div className="flex flex-col p-4 space-y-2">
      {children}
    </div>
  );
}

interface SidebarNavProps { children: React.ReactNode; }
export function SidebarNav({ children }: SidebarNavProps) {
  return (
    <nav className="flex-1 space-y-1">
      {children}
    </nav>
  );
}

interface SidebarItemProps {
  title: string;
  href: string;
  disabled?: boolean;
}
export function SidebarItem({ title, href, disabled }: SidebarItemProps) {
  const { pathname, search } = useLocation();
  const full = `${pathname}${search}`;
  const isActive = full === href;
  
  return (
    <Link
      to={href}
      aria-disabled={disabled}
      className={cn(
        "flex items-center px-3 py-2 text-sm font-medium rounded-md transition-colors",
        disabled
          ? "cursor-not-allowed opacity-50"
          : isActive
          ? "bg-accent text-accent-foreground"
          : "text-muted-foreground hover:bg-accent hover:text-accent-foreground"
      )}
    >
      {title}
    </Link>
  );
}
