import { Outlet, useParams, useNavigate } from "react-router-dom"
import { useEffect } from "react"
import { dashboardConfig } from "../config/dashboards"
import { Sidebar } from "./Sidebar"
import { Button } from "./ui/button"

export function Layout() {
    const navigate = useNavigate()
    const { dashboard } = useParams()

    const dashboards = Object.keys(dashboardConfig)
    const current = dashboard ?? "editor"

    useEffect(() => {
        // Ensure URL is valid
        if (current !== "editor" && !dashboardConfig[current]) {
            navigate("/app")
        }
    }, [current, navigate])

    return (
        <div className="flex h-screen w-screen flex-col">
            <header className="flex items-center justify-between px-6 py-4 border-b">
                <div className="text-xl font-bold">True Origin</div>
                <div className="flex gap-4">
                    <Button variant={current === "editor" ? "default" : "ghost"} onClick={() => navigate("/app")}>Editor</Button>
                    {dashboards.map((name) => (
                        <Button
                            key={name}
                            variant={current === name ? "default" : "ghost"}
                            onClick={() => navigate(`/app/${name}`)}
                        >
                            {dashboardConfig[name].label}
                        </Button>
                    ))}
                </div>
            </header>
            <div className="flex flex-1 overflow-hidden">
                <Sidebar dashboard={dashboard} />
                <main className="flex-1 overflow-auto p-6">
                    <Outlet />
                </main>
            </div>
        </div>
    )
}