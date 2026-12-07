import { Navigate } from 'react-router-dom'
import { IconHeadset } from '@tabler/icons-react'
import { Header } from '../components/Header'
import { useAuth } from '../context/AuthContext'

export function SupportDeskPage() {
  const { user } = useAuth()

  if (user && user.role !== 'SupportAgent' && user.role !== 'Admin') {
    return <Navigate to="/profile" replace />
  }

  return (
    <div className="app-shell">
      <Header />

      <main className="main-container">
        <div className="page-header">
          <div>
            <h1 className="page-title">Internal Support Desk</h1>
            <p className="page-subtitle">
              Agent workbench for application review, ticket summaries, and customer responses.
            </p>
          </div>
        </div>

        <section className="surface-card">
          <div className="module-header">
            <IconHeadset size={18} stroke={1.5} />
            <h2 className="card-title" style={{ margin: 0 }}>
              Support Queue Scheduled for Day 4
            </h2>
          </div>
          <p className="page-subtitle" style={{ marginTop: 8 }}>
            Your account ({user?.email}) is authenticated with the {user?.role} role. Ticket
            intake, Amazon Bedrock summarization, and Amazon Comprehend sentiment scoring will be
            enabled in upcoming milestones.
          </p>
        </section>
      </main>
    </div>
  )
}
