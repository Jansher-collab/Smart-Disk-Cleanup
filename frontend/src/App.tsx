import { HashRouter, Navigate, Route, Routes } from "react-router-dom";
import { AppLayout } from "./layouts/AppLayout";
import { DashboardPage } from "./pages/dashboard/DashboardPage";
import { AnalyzerPage } from "./pages/analyzer/AnalyzerPage";
import { LargeFilesPage } from "./pages/large-files/LargeFilesPage";
import { TempFilesPage } from "./pages/temp-files/TempFilesPage";
import { DuplicatesPage } from "./pages/duplicates/DuplicatesPage";
import { CleanupPage } from "./pages/cleanup/CleanupPage";
import { ReportsPage } from "./pages/reports/ReportsPage";
import { AnalyticsPage } from "./pages/analytics/AnalyticsPage";
import { HistoryPage } from "./pages/history/HistoryPage";
import { SettingsPage } from "./pages/settings/SettingsPage";
import { ROUTES } from "./constants/app";

function App() {
  return (
    <HashRouter>
      <AppLayout>
        <Routes>
          <Route path={ROUTES.dashboard} element={<DashboardPage />} />
          <Route path={ROUTES.analyzer} element={<AnalyzerPage />} />
          <Route path={ROUTES.largeFiles} element={<LargeFilesPage />} />
          <Route path={ROUTES.tempFiles} element={<TempFilesPage />} />
          <Route path={ROUTES.duplicates} element={<DuplicatesPage />} />
          <Route path={ROUTES.cleanup} element={<CleanupPage />} />
          <Route path={ROUTES.reports} element={<ReportsPage />} />
          <Route path={ROUTES.analytics} element={<AnalyticsPage />} />
          <Route path={ROUTES.history} element={<HistoryPage />} />
          <Route path={ROUTES.settings} element={<SettingsPage />} />
          <Route path="*" element={<Navigate to={ROUTES.dashboard} replace />} />
        </Routes>
      </AppLayout>
    </HashRouter>
  );
}

export default App;
