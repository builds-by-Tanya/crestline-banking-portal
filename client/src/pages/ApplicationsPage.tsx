import { useEffect, useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import {
  IconAlertCircle,
  IconCheck,
  IconChevronRight,
  IconFilePlus,
  IconInfoCircle,
} from '@tabler/icons-react'
import { Header } from '../components/Header'
import { applicationsApi, profileApi } from '../lib/api'
import {
  ApiError,
  type ApplicationStatus,
  type KycStatus,
  type ProductApplication,
} from '../types/api'

const STATUS_LABELS: Record<ApplicationStatus, string> = {
  Submitted: 'Submitted',
  UnderReview: 'Under Review',
  Approved: 'Approved',
  Rejected: 'Rejected',
}

function formatAmount(amount: number | null): string {
  if (amount === null || amount === undefined) return '—'
  return new Intl.NumberFormat('en-US', {
    style: 'currency',
    currency: 'USD',
    maximumFractionDigits: 2,
  }).format(amount)
}

function formatDate(iso: string): string {
  const date = new Date(iso)
  if (Number.isNaN(date.getTime())) return iso
  return date.toLocaleDateString(undefined, {
    year: 'numeric',
    month: 'short',
    day: '2-digit',
  })
}

export function ApplicationsPage() {
  const location = useLocation()
  const navigate = useNavigate()
  const createdName = (location.state as { createdProductName?: string } | null)
    ?.createdProductName

  const [applications, setApplications] = useState<ProductApplication[]>([])
  const [kycStatus, setKycStatus] = useState<KycStatus | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    let cancelled = false
    Promise.all([applicationsApi.mine(), profileApi.get().catch(() => null)])
      .then(([apps, profile]) => {
        if (cancelled) return
        setApplications(apps)
        setKycStatus(profile?.kycStatus ?? null)
      })
      .catch((err) => {
        if (!cancelled) {
          setError(err instanceof ApiError ? err.detail : 'Unable to load applications.')
        }
      })
      .finally(() => {
        if (!cancelled) setLoading(false)
      })

    return () => {
      cancelled = true
    }
  }, [])

  return (
    <div className="app-shell">
      <Header />

      <main className="main-container">
        <div className="page-header">
          <div>
            <h1 className="page-title">Product Applications</h1>
            <p className="page-subtitle">
              Track submitted banking product applications and open any row for its status timeline.
            </p>
          </div>

          <Link to="/products" className="primary-button link-button">
            <IconFilePlus size={15} stroke={1.5} />
            <span>New application</span>
          </Link>
        </div>

        {createdName && (
          <div className="alert alert-success" role="status">
            <IconCheck size={16} stroke={1.5} />
            <span>Application for {createdName} submitted successfully.</span>
          </div>
        )}

        {kycStatus === 'NotSubmitted' && (
          <div className="alert alert-info" role="status">
            <IconInfoCircle size={16} stroke={1.5} />
            <span>
              Your KYC verification documents have not been submitted yet.{' '}
              <Link to="/kyc" className="inline-link">
                Upload KYC documents
              </Link>{' '}
              to complete application review.
            </span>
          </div>
        )}

        {loading && (
          <div className="surface-card">
            <span className="muted-text">Loading applications...</span>
          </div>
        )}

        {error && (
          <div className="alert alert-error" role="alert">
            <IconAlertCircle size={16} stroke={1.5} />
            <span>{error}</span>
          </div>
        )}

        {!loading && !error && applications.length === 0 && (
          <div className="surface-card empty-state">
            <p className="muted-text" style={{ margin: '0 0 12px 0' }}>
              You have not submitted any banking product applications yet.
            </p>
            <Link to="/products" className="secondary-button link-button">
              Browse banking products
            </Link>
          </div>
        )}

        {!loading && !error && applications.length > 0 && (
          <div className="surface-card table-card">
            <table className="data-table">
              <thead>
                <tr>
                  <th>Reference</th>
                  <th>Product</th>
                  <th>Requested Amount</th>
                  <th>Submitted</th>
                  <th>KYC Docs</th>
                  <th>Status</th>
                  <th aria-label="Details" />
                </tr>
              </thead>
              <tbody>
                {applications.map((app) => (
                  <tr
                    key={app.id}
                    className="clickable-row"
                    onClick={() => navigate(`/applications/${app.id}`)}
                  >
                    <td className="mono tabular-nums">{app.referenceNumber}</td>
                    <td>
                      <div className="table-primary-text">{app.productName}</div>
                      <div className="table-secondary-text mono">{app.productCode}</div>
                    </td>
                    <td className="tabular-nums">{formatAmount(app.requestedAmount)}</td>
                    <td className="tabular-nums">{formatDate(app.submittedAt)}</td>
                    <td className="tabular-nums">{app.kycDocumentCount}</td>
                    <td>
                      <span className={`status-badge status-${app.status.toLowerCase()}`}>
                        {STATUS_LABELS[app.status] ?? app.status}
                      </span>
                    </td>
                    <td style={{ textAlign: 'right' }}>
                      <Link
                        to={`/applications/${app.id}`}
                        className="inline-link row-chevron"
                        onClick={(e) => e.stopPropagation()}
                        aria-label={`View ${app.referenceNumber}`}
                      >
                        <IconChevronRight size={16} stroke={1.5} />
                      </Link>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </main>
    </div>
  )
}
