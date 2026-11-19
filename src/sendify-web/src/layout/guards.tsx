import { useTranslation } from 'react-i18next'
import { Navigate, Outlet, useLocation } from 'react-router-dom'

import { safeReturnPath } from '../auth/returnPath.ts'
import { useAuthStore } from '../stores/authStore.ts'

export function SessionLoading() {
  const { t } = useTranslation()
  return (
    <p aria-busy="true" className="text-lg">
      {t('auth.sessionLoading')}
    </p>
  )
}

export function ProtectedRoute() {
  const status = useAuthStore((state) => state.status)
  const location = useLocation()

  if (status === 'unknown') {
    return <SessionLoading />
  }

  if (status !== 'authenticated') {
    return <Navigate to="/login" replace state={{ from: location.pathname }} />
  }

  return <Outlet />
}

export function GuestRoute() {
  const status = useAuthStore((state) => state.status)
  const location = useLocation()

  if (status === 'unknown') {
    return <SessionLoading />
  }

  if (status === 'authenticated') {
    return <Navigate to={safeReturnPath(location.state)} replace />
  }

  return <Outlet />
}
