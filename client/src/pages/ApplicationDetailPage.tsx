import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import {
  IconAlertCircle,
  IconArrowLeft,
  IconCheck,
  IconClock,
  IconFileCheck,
  IconX,
} from '@tabler/icons-react'
import { Header } from '../components/Header'
import { applicationsApi } from '../lib/api'
import {
  ApiError,
  type ApplicationStatus,
  type ProductApplicationDetail,
} from '../types/api'

const STATUS_LABELS: Record<ApplicationStatus, string> = {
  Submitted: 'Submitted',
  UnderReview: 'Under Review',
  Approved: 'Approved',
  Rejected: 'Rejected',
}

function formatAmount(amount: number | null): string {
  if (amount === null || amount === undefined) return 'N/A'
  return new Intl.NumberFormat('en-US', {
    style: 'currency',
    currency: 'USD',
    maximumFractionDigits: 2,
  }).format(amount)
}

function formatDateTime(iso: string): string {
  const date = new Date(iso)
  if (Number.isNaN(date.getTime())) return iso
  return date.toLocaleString(undefined, {
    year: 'numeric',
    month: 'short',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
  })
}

export function ApplicationDetailPage() {
  const { id } = useParams<{ id: string }>()
  const [detail, setDetail] = useState<ProductApplicationDetail | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    if (!id) return
    let cancelled = false
    setLoading(true)
    setError('')

    applicationsApi
      .get(id)
      .then((res) => {
        if (!cancelled) setDetail(res)
      })
      .catch((err) => {
        if (!cancelled) {
          setError(err instanceof ApiError ? err.detail : 'Unable to load application details.')
        }
      })
      .finally(() => {
        if (!cancelled) setLoading(false)
      })

    return () => {
      cancelled = true
    }
  }, [id])

  const stepState = (step: 1 | 2 | 3, status: ApplicationStatus) => {
    if (step === 1) return 'completed'
    if (step === 2) {
      if (status === 'Submitted') return 'upcoming'
      if (status === 'UnderReview') return 'current-review'
      return 'completed'
    }
    if (status === 'Approved') return 'final-approved'
    if (status === 'Rejected') return 'final-rejected'
    return 'upcoming'
  }

  return (
    <div className="app-shell">
      <Header />

      <main className="main-container">
        <div className="back-row">
          <Link to="/applications" className="secondary-button link-button">
            <IconArrowLeft size={15} stroke={1.5} />
            <span>Back to applications</span>
          </Link>
        </div>

        {loading && (
          <div className="surface-card">
            <span className="muted-text">Loading application timeline...</span>
          </div>
        )}

        {error && (
          <div className="alert alert-error" role="alert">
            <IconAlertCircle size={16} stroke={1.5} />
            <span>{error}</span>
          </div>
        )}

        {!loading && !error && detail && (
          <div className="detail-stack">
            <section className="surface-card">
              <div className="detail-header-row">
                <div>
                  <div className="detail-ref mono tabular-nums">{detail.referenceNumber}</div>
                  <h1 className="page-title" style={{ marginTop: 4 }}>
                    {detail.productName}
                  </h1>
                  <p className="page-subtitle">
                    {detail.productCode} &middot; {detail.productCategory}
                  </p>
                </div>

                <div className="detail-header-right">
                  <span className={`status-badge status-${detail.status.toLowerCase()}`}>
                    {STATUS_LABELS[detail.status] ?? detail.status}
                  </span>
                  <div className="detail-amount tabular-nums">
                    Requested: {formatAmount(detail.requestedAmount)}
                  </div>
                </div>
              </div>

              <div className="progress-tracker" aria-label="Application progress">
                <div className={`progress-step ${stepState(1, detail.status)}`}>
                  <div className="step-node">
                    <IconCheck size={14} stroke={1.5} />
                  </div>
                  <div className="step-label">Submitted</div>
                </div>

                <div className="progress-connector" />

                <div className={`progress-step ${stepState(2, detail.status)}`}>
                  <div className="step-node">
                    {detail.status === 'UnderReview' ? (
                      <IconClock size={14} stroke={1.5} />
                    ) : (
                      <IconCheck size={14} stroke={1.5} />
                    )}
                  </div>
                  <div className="step-label">Under Review</div>
                </div>

                <div className="progress-connector" />

                <div className={`progress-step ${stepState(3, detail.status)}`}>
                  <div className="step-node">
                    {detail.status === 'Rejected' ? (
                      <IconX size={14} stroke={1.5} />
                    ) : (
                      <IconCheck size={14} stroke={1.5} />
                    )}
                  </div>
                  <div className="step-label">
                    {detail.status === 'Rejected' ? 'Rejected' : 'Approved'}
                  </div>
                </div>
              </div>

              {detail.purpose && (
                <div className="purpose-box">
                  <span className="purpose-label">Application Purpose:</span> {detail.purpose}
                </div>
              )}
            </section>

            {(detail.status === 'Approved' || detail.status === 'Rejected') && (
              <section
                className={`alert ${detail.status === 'Approved' ? 'alert-success' : 'alert-error'}`}
                style={{ marginBottom: 0 }}
              >
                {detail.status === 'Approved' ? (
                  <IconCheck size={17} stroke={1.5} />
                ) : (
                  <IconAlertCircle size={17} stroke={1.5} />
                )}
                <div>
                  <div style={{ fontWeight: 600 }}>
                    Application {detail.status === 'Approved' ? 'Approved' : 'Declined'}
                    {detail.reviewedAt && (
                      <span className="tabular-nums" style={{ fontWeight: 400 }}>
                        {' '}
                        on {formatDateTime(detail.reviewedAt)}
                      </span>
                    )}
                  </div>
                  {detail.decisionNotes && (
                    <div style={{ marginTop: 4 }}>{detail.decisionNotes}</div>
                  )}
                </div>
              </section>
            )}

            <div className="detail-two-col">
              <section className="surface-card">
                <h2 className="card-title">Status History</h2>
                {detail.statusHistory.length === 0 ? (
                  <span className="muted-text">No status transitions recorded.</span>
                ) : (
                  <ol className="timeline-list">
                    {detail.statusHistory.map((item) => (
                      <li key={item.id} className="timeline-item">
                        <div className="timeline-top">
                          <span className="timeline-transition">
                            {item.fromStatus
                              ? `${STATUS_LABELS[item.fromStatus] ?? item.fromStatus} -> ${STATUS_LABELS[item.toStatus] ?? item.toStatus}`
                              : STATUS_LABELS[item.toStatus] ?? item.toStatus}
                          </span>
                          <span className="timeline-time tabular-nums">
                            {formatDateTime(item.changedAt)}
                          </span>
                        </div>
                        <div className="timeline-actor">Updated by {item.changedByRole}</div>
                        {item.notes && <div className="timeline-notes">{item.notes}</div>}
                      </li>
                    ))}
                  </ol>
                )}
              </section>

              <section className="surface-card">
                <div className="section-header-inline">
                  <h2 className="card-title" style={{ margin: 0 }}>
                    Attached KYC Documents
                  </h2>
                  <Link to="/kyc" className="inline-link">
                    Manage KYC
                  </Link>
                </div>

                {detail.kycDocuments.length === 0 ? (
                  <div style={{ marginTop: 12 }}>
                    <p className="muted-text" style={{ margin: '0 0 10px 0' }}>
                      No KYC documents are attached specifically to this application yet.
                    </p>
                    <Link to="/kyc" className="secondary-button link-button">
                      <IconFileCheck size={14} stroke={1.5} />
                      <span>Upload documents</span>
                    </Link>
                  </div>
                ) : (
                  <ul className="doc-summary-list">
                    {detail.kycDocuments.map((doc) => (
                      <li key={doc.id} className="doc-summary-item">
                        <div>
                          <div className="table-primary-text">{doc.originalFileName}</div>
                          <div className="table-secondary-text tabular-nums">
                            {doc.documentType} &middot; {formatDateTime(doc.uploadedAt)}
                          </div>
                        </div>
                        <span className={`status-badge status-${doc.status.toLowerCase()}`}>
                          {doc.status}
                        </span>
                      </li>
                    ))}
                  </ul>
                )}
              </section>
            </div>
          </div>
        )}
      </main>
    </div>
  )
}
