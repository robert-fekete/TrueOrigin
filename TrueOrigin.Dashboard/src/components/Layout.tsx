import { Outlet, useParams, useNavigate } from "react-router-dom"
import { useEffect } from "react"
import { dashboardConfig } from "../config/dashboards"
import { Sidebar } from "./Sidebar"
import { Header } from "./Header"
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
      <div className="flex-1 flex flex-col overflow-auto">
        <Header />
        <div className="flex h-screen overflow-hidden">
      <Sidebar />
        <div className="flex-1 overflow-auto">
          <Outlet />
        </div>
      </div>
    </div>
    )
}