import { BrowserRouter, Routes, Route, useParams, useSearchParams, Navigate } from "react-router-dom"
import { Layout } from "./components/Layout"
import EditorView from "./views/EditorView"
import DashboardView from "./views/DashboardView"
import './App.css'

function AppRoutes() {
    return (
        <Routes>
            <Route path="/app" element={<Layout />}>
                <Route index element={<EditorView />} />
                <Route path=":dashboard" element={<DashboardWrapper />} />
            </Route>
            <Route path="*" element={<Navigate to="/app" />} />
        </Routes>
    )
}

function DashboardWrapper() {
    const { dashboard } = useParams()
    if (!dashboard) return null
    return <DashboardView dashboardName={dashboard} />
}

export default function App() {
    return (
        <BrowserRouter>
            <AppRoutes />
        </BrowserRouter>
    )
}

