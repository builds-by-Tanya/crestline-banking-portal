import { useCallback, useEffect, useState } from 'react'
import { Link, Navigate, useParams } from 'react-router-dom'
import {
  IconAlertCircle,
  IconArrowLeft,
  IconCheck,
  IconClock,
  IconExternalLink,
  IconX,
} from '@tabler/icons-react'
import { Header } from '../components/Header'
import { useAuth } from '../context/AuthContext'
import { kycApi, reviewApi } from '../lib/api'
import { formatINR } from '../lib/currency'
import {
  formatIndianDate,
  formatIndianDateTime,
  formatIndianPhone,
} from '../lib/formatters'
import {
  ApiError,
  type ApplicationStatus,
  type EmailDeliveryStatus,
  type ReviewApplicationDetail,
} from '../types/api'

const STATUS_LABELS: Record<ApplicationStatus, string> = {
  Submitted: 'Submitted',
  UnderReview: 'Under Review',
  Approved: 'Approved',
  Rejected: 'Rejected',
}

const DELIVERY_LABELS: Record<EmailDeliveryStatus, string> = {
  NotAttempted: 'In-app notification created.',
  Sent: 'Decision email sent via Amazon SES.',
  SimulatedLocal: 'Decision email logged via local development fallback.',
  Failed: 'Decision saved; external email delivery failed.',
}

function formatAmount(amount: number | null): string {
  if (amount === null || amount === undefined) return 'N/A'
  return formatINR(amount)
}

function formatDateTime(iso: string): string {
  return formatIndianDateTime(iso)
}

export function ReviewDetailPage() {
  const { id } = useParams<{ id: string }>()
  const { user } = useAuth()
  const isStaff = user?.role === 'Admin' || user?.role === 'SupportAgent'

  const [detail, setDetail] = useState<ReviewApplicationDetail | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  const [notes, setNotes] = useState('')
  const [actionError, setActionError] = useState('')
  const [actionSuccess, setActionSuccess] = useState('')
  const [busyAction, setBusyAction] = useState(false)
  const [busyDocId, setBusyDocId] = useState<string | null>(null)

  const loadDetail = useCallback(async () => {
    if (!id) return
    const res = await reviewApi.getApplication(id)
    setDetail(res)
  }, [id])

  useEffect(() => {
    if (!isStaff || !id) return
    let cancelled = false
    setLoading(true)
    setError('')
    loadDetail()
      .catch((err) => {
        if (!cancelled) {
          setError(err instanceof ApiError ? err.detail : 'Unable to load application.')
        }
      })
      .finally(() => {
        if (!cancelled) setLoading(false)
      })
    return () => {
      cancelled = true
    }
  }, [isStaff, id, loadDetail])

  if (user && !isStaff) {
    return <Navigate to="/products" replace />
  }

  const handleDecision = async (targetStatus: ApplicationStatus) => {
    if (!id || !detail) return
    setActionError('')
    setActionSuccess('')

    const trimmedNotes = notes.trim()
    if (targetStatus === 'Rejected' && !trimmedNotes) {
      setActionError('Provide decision notes explaining the rejection reason.')
      return
    }

    setBusyAction(true)
    try {
      const result = await reviewApi.updateStatus(id, targetStatus, trimmedNotes || null)
      setDetail((prev) => (prev ? { ...prev, application: result.application } : prev))
      setNotes('')
      const deliveryNote = DELIVERY_LABELS[result.emailDeliveryStatus] ?? ''
      setActionSuccess(
        `Status updated to ${STATUS_LABELS[result.application.status]}. ${deliveryNote}`,
      )
    } catch (err) {
      setActionError(err instanceof ApiError ? err.detail : 'Unable to update application status.')
    } finally {
      setBusyAction(false)
    }
  }

  const handleViewDocument = async (docId: string) => {
    setBusyDocId(docId)
    setActionError('')
    try {
      const { url } = await kycApi.getDownloadUrl(docId)
      window.open(url, '_blank', 'noopener,noreferrer')
    } catch (err) {
      setActionError(err instanceof ApiError ? err.detail : 'Unable to open document.')
    } finally {
      setBusyDocId(null)
    }
  }

  const handleReviewDoc = async (docId: string, status: 'Verified' | 'Rejected') => {
    setBusyDocId(docId)
    setActionError('')
    try {
      await reviewApi.reviewKyc(docId, status, null)
      await loadDetail()
    } catch (err) {
      setActionError(err instanceof ApiError ? err.detail : 'Unable to update document status.')
    } finally {
      setBusyDocId(null)
    }
  }

  const app = detail?.application
  const profile = detail?.customerProfile
  const isFinalized = app?.status === 'Approved' || app?.status === 'Rejected'

  return (
    <div className="app-shell">
      <Header />

      <main className="main-container">
        <div className="back-row">
          <Link to="/review" className="secondary-button link-button">
            <IconArrowLeft size={15} stroke={1.5} />
            <span>Back to review queue</span>
          </Link>
        </div>

        {loading && (
          <div className="surface-card">
            <span className="muted-text">Loading underwriting record...</span>
          </div>
        )}

        {error && (
          <div className="alert alert-error" role="alert">
            <IconAlertCircle size={16} stroke={1.5} />
            <span>{error}</span>
          </div>
        )}

        {!loading && !error && detail && app && profile && (
          <div className="review-layout">
            <div className="detail-stack">
              <section className="surface-card">
                <div className="detail-header-row">
                  <div>
                    <div className="detail-ref mono tabular-nums">{app.referenceNumber}</div>
                    <h1 className="page-title" style={{ marginTop: 4 }}>
                      {app.productName}
                    </h1>
                    <p className="page-subtitle">
                      {app.productCode} &middot; Submitted{' '}
                      <span className="tabular-nums">{formatDateTime(app.submittedAt)}</span>
                    </p>
                  </div>

                  <span className={`status-badge status-${app.status.toLowerCase()}`}>
                    {STATUS_LABELS[app.status] ?? app.status}
                  </span>
                </div>

                <table className="meta-table" style={{ marginTop: 14 }}>
                  <tbody>
                    <tr>
                      <th>Requested Amount</th>
                      <td className="tabular-nums">{formatAmount(app.requestedAmount)}</td>
                    </tr>
                    <tr>
                      <th>Purpose</th>
                      <td>{app.purpose || '—'}</td>
                    </tr>
                    {app.decisionNotes && (
                      <tr>
                        <th>Decision Notes</th>
                        <td>{app.decisionNotes}</td>
                      </tr>
                    )}
                  </tbody>
                </table>
              </section>

              <section className="surface-card">
                <div className="section-header-inline">
                  <h2 className="card-title" style={{ margin: 0 }}>
                    Customer Profile Snapshot
                  </h2>
                  <span className={`status-badge status-${profile.kycStatus.toLowerCase()}`}>
                    KYC: {profile.kycStatus}
                  </span>
                </div>

                <table className="meta-table" style={{ marginTop: 10 }}>
                  <tbody>
                    <tr>
                      <th>Applicant</th>
                      <td>
                        {profile.firstName} {profile.lastName}
                      </td>
                    </tr>
                    <tr>
                      <th>Email / Mobile</th>
                      <td className="tabular-nums">
                        {profile.email} &middot; {formatIndianPhone(profile.phoneNumber)}
                      </td>
                    </tr>
                    <tr>
                      <th>Date of Birth</th>
                      <td className="tabular-nums">
                        {profile.dateOfBirth
                          ? formatIndianDate(profile.dateOfBirth)
                          : 'Not provided'}
                      </td>
                    </tr>
                    <tr>
                      <th>Address &amp; PIN</th>
                      <td>
                        {profile.addressLine1
                          ? `${profile.addressLine1}, ${profile.city}, ${profile.state} - ${profile.postalCode}`
                          : 'Not provided'}
                      </td>
                    </tr>
                    <tr>
                      <th>Employment &amp; Income</th>
                      <td className="tabular-nums">
                        {profile.employmentStatus || 'Not specified'} &middot;{' '}
                        {formatAmount(profile.annualIncome)}/yr
                      </td>
                    </tr>
                  </tbody>
                </table>
              </section>

              <section className="surface-card">
                <h2 className="card-title">KYC Documents</h2>

                {detail.customerKycDocuments.length === 0 ? (
                  <span className="muted-text">No KYC documents uploaded by this customer.</span>
                ) : (
                  <ul className="doc-summary-list">
                    {detail.customerKycDocuments.map((doc) => (
                      <li key={doc.id} className="doc-summary-item">
                        <div>
                          <div className="table-primary-text">{doc.originalFileName}</div>
                          <div className="table-secondary-text tabular-nums">
                            {doc.documentType} &middot; {formatDateTime(doc.uploadedAt)}
                          </div>
                        </div>

                        <div className="row-actions">
                          <span className={`status-badge status-${doc.status.toLowerCase()}`}>
                            {doc.status}
                          </span>
                          <button
                            type="button"
                            className="secondary-button"
                            disabled={busyDocId === doc.id}
                            onClick={() => void handleViewDocument(doc.id)}
                          >
                            <IconExternalLink size={14} stroke={1.5} />
                            <span>View Document</span>
                          </button>
                          {doc.status === 'Pending' && (
                            <>
                              <button
                                type="button"
                                className="secondary-button approve-inline-button"
                                disabled={busyDocId === doc.id}
                                onClick={() => void handleReviewDoc(doc.id, 'Verified')}
                              >
                                <IconCheck size={14} stroke={1.5} />
                                <span>Verify</span>
                              </button>
                              <button
                                type="button"
                                className="secondary-button danger-button"
                                disabled={busyDocId === doc.id}
                                onClick={() => void handleReviewDoc(doc.id, 'Rejected')}
                              >
                                <IconX size={14} stroke={1.5} />
                                <span>Reject</span>
                              </button>
                            </>
                          )}
                        </div>
                      </li>
                    ))}
                  </ul>
                )}
              </section>
            </div>

            <div className="detail-stack">
              <section className="surface-card">
                <h2 className="card-title">Decision Controls</h2>

                {actionError && (
                  <div className="alert alert-error" role="alert">
                    <IconAlertCircle size={16} stroke={1.5} />
                    <span>{actionError}</span>
                  </div>
                )}

                {actionSuccess && (
                  <div className="alert alert-success" role="status">
                    <IconCheck size={16} stroke={1.5} />
                    <span>{actionSuccess}</span>
                  </div>
                )}

                {isFinalized ? (
                  <div className="info-note">
                    <IconCheck size={15} stroke={1.5} />
                    <span>
                      This application is finalized ({STATUS_LABELS[app.status]}). No further status
                      changes are allowed.
                    </span>
                  </div>
                ) : (
                  <div className="form-stack">
                    <div className="field">
                      <label htmlFor="review-notes">
                        Reviewer notes (required when rejecting)
                      </label>
                      <textarea
                        id="review-notes"
                        rows={3}
                        maxLength={1000}
                        value={notes}
                        onChange={(e) => setNotes(e.target.value)}
                        placeholder="Record underwriting rationale or conditions"
                      />
                    </div>

                    <div className="decision-buttons">
                      {app.status === 'Submitted' && (
                        <button
                          type="button"
                          className="secondary-button"
                          disabled={busyAction}
                          onClick={() => void handleDecision('UnderReview')}
                        >
                          <IconClock size={15} stroke={1.5} />
                          <span>Mark Under Review</span>
                        </button>
                      )}

                      <button
                        type="button"
                        className="primary-button"
                        disabled={busyAction}
                        onClick={() => void handleDecision('Approved')}
                      >
                        <IconCheck size={15} stroke={1.5} />
                        <span>Approve Application</span>
                      </button>

                      <button
                        type="button"
                        className="secondary-button danger-button"
                        style={{ height: 36 }}
                        disabled={busyAction}
                        onClick={() => void handleDecision('Rejected')}
                      >
                        <IconX size={15} stroke={1.5} />
                        <span>Reject Application</span>
                      </button>
                    </div>
                  </div>
                )}
              </section>

              <section className="surface-card">
                <h2 className="card-title">Status History</h2>
                <ol className="timeline-list">
                  {app.statusHistory.map((item) => (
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
                      <div className="timeline-actor">{item.changedByRole}</div>
                      {item.notes && <div className="timeline-notes">{item.notes}</div>}
                    </li>
                  ))}
                </ol>
              </section>
            </div>
          </div>
        )}
      </main>
    </div>
  )
}
