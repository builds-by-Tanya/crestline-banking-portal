import { Link } from 'react-router-dom'
import { IconAlertCircle, IconArrowLeft } from '@tabler/icons-react'
import { Header } from '../components/Header'
import { useAuth } from '../context/AuthContext'

export function NotFoundPage() {
  const { user } = useAuth()
  const homePath =
    user?.role === 'SupportAgent' || user?.role === 'Admin'
      ? '/support-desk'
      : '/applications'

  return (
    <div className="app-shell">
      <Header />

      <main className="main-container">
        <section className="surface-card empty-state" style={{ maxWidth: 520, margin: '32px auto' }}>
          <IconAlertCircle size={28} stroke={1.5} className="muted-text" />
          <h1 className="page-title" style={{ marginTop: 12 }}>
            Page not found
          </h1>
          <p className="page-subtitle" style={{ marginTop: 6, marginBottom: 18 }}>
            The requested route does not exist or has been moved.
          </p>
          <Link to={user ? homePath : '/'} className="primary-button link-button">
            <IconArrowLeft size={15} stroke={1.5} />
            <span>{user ? 'Return to dashboard' : 'Return to overview'}</span>
          </Link>
        </section>
      </main>
    </div>
  )
}
