import { Link, useParams } from "react-router-dom";
import { cn } from "../lib/utils";
import { dashboardConfig } from "../config/dashboards";

export function Sidebar() {
    const { dashboard } = useParams();

    const currentDashboard = dashboardConfig[dashboard ?? ""];
    const variants = currentDashboard?.variants ?? [];

    return (
        <div className="w-60 bg-muted p-4 border-r h-full">
            <h2 className="text-xl font-semibold mb-4">Variants</h2>
            {variants.length === 0 && <p className="text-muted-foreground">No variants</p>}
            <ul className="space-y-2">
                {variants.map((variant: string) => (
                    <li key={variant}>
                        <Link
                            to={`?variant=${variant}`}
                            className={cn(
                                "block px-4 py-2 rounded hover:bg-accent",
                                window.location.search.includes(variant) && "bg-accent text-accent-foreground"
                            )}
                        >
                            {variant}
                        </Link>
                    </li>
                ))}
            </ul>
        </div>
    );
}

export default Sidebar;