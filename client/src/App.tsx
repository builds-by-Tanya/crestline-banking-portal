import { useCallback, useEffect, useState } from 'react'
import {
  IconAlertCircle,
  IconBuildingBank,
  IconCircleCheck,
  IconFileUpload,
  IconHeadset,
  IconLoader2,
  IconRefresh,
  IconShieldCheck,
} from '@tabler/icons-react'
import crestlineMark from './assets/crestline-mark.svg'
import './App.css'

type ActiveWorkspace = 'portal' | 'support'

interface HealthPayload {
  status: string
  service: string
  timestamp: string
}

type HealthState =
  | { status: 'checking' }
  | { status: 'ok'; payload: HealthPayload }
  | { status: 'offline'; reason: string }

const API_BASE_URL = import.meta.env.VITE_API_URL ?? 'http://localhost:5021'

function App() {
  const [workspace, setWorkspace] = useState<ActiveWorkspace>('portal')
  const [health, setHealth] = useState<HealthState>({ status: 'checking' })

  const checkHealth = useCallback(async () => {
    setHealth({ status: 'checking' })
    try {
      const response = await fetch(`${API_BASE_URL}/api/health`)
      if (!response.ok) {
        setHealth({ status: 'offline', reason: `HTTP ${response.status}` })
        return
      }
      const payload = (await response.json()) as HealthPayload
      setHealth({ status: 'ok', payload })
    } catch {
      setHealth({ status: 'offline', reason: 'Unreachable' })
    }
  }, [])

  useEffect(() => {
    void checkHealth()
  }, [checkHealth])

  return (
    <div className="app-shell">
      <header className="top-header">
        <div className="header-left">
          <a href="/" className="brand">
            <img src={crestlineMark} alt="Crestline Banking" className="brand-mark" />
            <span>Crestline Banking</span>
          </a>

          <nav className="header-nav" aria-label="Primary workspaces">
            <button
              type="button"
              className={`nav-item ${workspace === 'portal' ? 'active' : ''}`}
              onClick={() => setWorkspace('portal')}
            >
              <IconBuildingBank size={17} stroke={1.5} />
              <span>Customer Portal</span>
            </button>
            <button
              type="button"
              className={`nav-item ${workspace === 'support' ? 'active' : ''}`}
              onClick={() => setWorkspace('support')}
            >
              <IconHeadset size={17} stroke={1.5} />
              <span>Support Desk</span>
            </button>
          </nav>
        </div>

        <div
          className={`health-badge ${health.status === 'ok' ? 'ok' : health.status === 'offline' ? 'offline' : ''}`}
          title={
            health.status === 'ok'
              ? `Service: ${health.payload.service} (${health.payload.timestamp})`
              : health.status === 'offline'
                ? health.reason
                : 'Checking API health'
          }
        >
          {health.status === 'checking' && <IconLoader2 size={14} stroke={1.5} />}
          {health.status === 'ok' && <IconCircleCheck size={14} stroke={1.5} />}
          {health.status === 'offline' && <IconAlertCircle size={14} stroke={1.5} />}
          <span>
            API:{' '}
            {health.status === 'ok'
              ? 'Connected'
              : health.status === 'offline'
                ? health.reason
                : 'Checking'}
          </span>
        </div>
      </header>

      <main className="main-container">
        <div className="page-header">
          <div>
            <h1 className="page-title">
              {workspace === 'portal' ? 'Customer Portal' : 'Internal Support Desk'}
            </h1>
            <p className="page-subtitle">
              {workspace === 'portal'
                ? 'Account onboarding, product applications, and KYC document verification.'
                : 'Case review workbench, ticket summaries, and response drafting tools.'}
            </p>
          </div>

          <button type="button" className="primary-button" onClick={() => void checkHealth()}>
            <IconRefresh size={15} stroke={1.5} />
            <span>Verify API</span>
          </button>
        </div>

        <section className="module-grid" aria-label="Planned workspace modules">
          {workspace === 'portal' ? (
            <>
              <div className="module-card">
                <div className="module-header">
                  <IconShieldCheck size={18} stroke={1.5} />
                  <h2 className="module-name">Profile &amp; Authentication</h2>
                </div>
                <p className="module-desc">
                  Customer registration, identity profile management, and JWT session handling.
                </p>
              </div>
              <div className="module-card">
                <div className="module-header">
                  <IconBuildingBank size={18} stroke={1.5} />
                  <h2 className="module-name">Product Applications</h2>
                </div>
                <p className="module-desc">
                  Retail checking, savings, and credit line applications with live status tracking.
                </p>
              </div>
              <div className="module-card">
                <div className="module-header">
                  <IconFileUpload size={18} stroke={1.5} />
                  <h2 className="module-name">KYC Document Intake</h2>
                </div>
                <p className="module-desc">
                  Pre-signed document uploads backed by Amazon S3 and SES/SNS status alerts.
                </p>
              </div>
            </>
          ) : (
            <>
              <div className="module-card">
                <div className="module-header">
                  <IconHeadset size={18} stroke={1.5} />
                  <h2 className="module-name">Ticket Summarization</h2>
                </div>
                <p className="module-desc">
                  Structured case summaries and sentiment scoring via Amazon Bedrock and Comprehend.
                </p>
              </div>
              <div className="module-card">
                <div className="module-header">
                  <IconShieldCheck size={18} stroke={1.5} />
                  <h2 className="module-name">Drafting &amp; Next-Best Action</h2>
                </div>
                <p className="module-desc">
                  Policy-aligned response suggestions and recommended escalation workflows.
                </p>
              </div>
            </>
          )}
        </section>

        <section className="surface-card" aria-label="Service status">
          <h2 className="card-title">Environment Diagnostics</h2>
          <table className="meta-table">
            <tbody>
              <tr>
                <th>API Base URL</th>
                <td className="mono tabular-nums">{API_BASE_URL}</td>
              </tr>
              <tr>
                <th>Health Endpoint</th>
                <td className="mono tabular-nums">GET /api/health</td>
              </tr>
              <tr>
                <th>Last Health Response</th>
                <td className="mono tabular-nums">
                  {health.status === 'ok'
                    ? `${health.payload.status} (${health.payload.service}) at ${health.payload.timestamp}`
                    : health.status === 'offline'
                      ? `Unavailable (${health.reason})`
                      : 'Pending'}
                </td>
              </tr>
            </tbody>
          </table>
        </section>
      </main>
    </div>
  )
}

export default App
