import {
  BrowserRouter,
  Routes,
  Route,
  useParams,
  Navigate,
} from "react-router-dom";
import { Layout } from "./components/Layout";
import EditorView from "./views/browser/EditorView";
import DashboardView from "./views/dashboard/DashboardView";
import "./App.css";
import BrowserView from "./views/browser/BrowserView";

function AppRoutes() {
  return (
    <Routes>
      <Route path="/app" element={<Layout />}>
        <Route index element={<Navigate to="/app/browser" replace />} />{" "}
        {/* Redirect /app to /app/editor */}
        <Route path="editor" element={<EditorView />} />
        <Route path="browser" element={<BrowserView />} />
        <Route path="dashboard/:dashboard" element={<DashboardWrapper />} />
      </Route>
      <Route path="*" element={<Navigate to="/app/browser" replace />} />
    </Routes>
  );
}

function DashboardWrapper() {
  const { dashboard } = useParams();
  if (!dashboard) return null;
  return <DashboardView dashboardName={dashboard} />;
}

export default function App() {
  return (
    <BrowserRouter>
      <AppRoutes />
    </BrowserRouter>
  );
}
