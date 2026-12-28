import { BrowserRouter, Route, Routes } from 'react-router-dom'

import { GuestRoute, ProtectedRoute } from './layout/guards.tsx'
import { RootLayout } from './layout/RootLayout.tsx'
import { OtpVerificationPage } from './pages/auth/OtpVerificationPage.tsx'
import { PhoneEntryPage } from './pages/auth/PhoneEntryPage.tsx'
import { AboutPage } from './pages/AboutPage.tsx'
import { HomePage } from './pages/HomePage.tsx'
import { NotFoundPage } from './pages/NotFoundPage.tsx'
import { DashboardPlaceholder } from './pages/placeholders.tsx'
import { SenderDashboardPage } from './pages/sendRequests/SenderDashboardPage.tsx'
import { SenderMatchesPage } from './pages/sendRequests/SenderMatchesPage.tsx'
import { SendRequestFormPage } from './pages/sendRequests/SendRequestFormPage.tsx'
import { TravelerDashboardPage } from './pages/trips/TravelerDashboardPage.tsx'
import { TripMatchesPage } from './pages/trips/TripMatchesPage.tsx'
import { TripPostingPage } from './pages/trips/TripPostingPage.tsx'

export function AppRoutes() {
  return (
    <Routes>
      <Route element={<RootLayout />}>
        <Route index element={<HomePage />} />
        <Route path="about" element={<AboutPage />} />
        <Route element={<GuestRoute />}>
          <Route path="login" element={<PhoneEntryPage />} />
          <Route path="login/verify" element={<OtpVerificationPage />} />
        </Route>
        <Route element={<ProtectedRoute />}>
          <Route path="dashboard" element={<DashboardPlaceholder />} />
          <Route path="traveler" element={<TravelerDashboardPage />} />
          <Route path="traveler/trips/new" element={<TripPostingPage />} />
          <Route path="traveler/trips/:id/matches" element={<TripMatchesPage />} />
          <Route path="sender" element={<SenderDashboardPage />} />
          <Route path="sender/requests/new" element={<SendRequestFormPage />} />
          <Route path="sender/requests/:id/matches" element={<SenderMatchesPage />} />
        </Route>
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  )
}

export function App() {
  return (
    <BrowserRouter>
      <AppRoutes />
    </BrowserRouter>
  )
}
