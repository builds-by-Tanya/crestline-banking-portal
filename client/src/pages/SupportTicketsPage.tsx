import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router-dom'
import {
  IconAlertCircle,
  IconChevronRight,
  IconMessagePlus,
  IconX,
} from '@tabler/icons-react'
import { Header } from '../components/Header'
import { applicationsApi, ticketsApi } from '../lib/api'
import {
  ApiError,
  type ProductApplication,
  type SupportTicketListItem,
  type TicketCategory,
  type TicketStatus,
} from '../types/api'

const CATEGORY_OPTIONS: Array<{ value: TicketCategory; label: string }> = [
  { value: 'ApplicationStatus', label: 'Application Status' },
  { value: 'KycVerification', label: 'KYC Verification' },
  { value: 'AccountAccess', label: 'Account Access' },
  { value: 'ProductInquiry', label: 'Product Inquiry' },
  { value: 'BillingOrFees', label: 'Billing or Fees' },
  { value: 'General', label: 'General' },
]

const CATEGORY_LABELS: Record<TicketCategory, string> = {
  AccountAccess: 'Account Access',
  ApplicationStatus: 'Application Status',
  KycVerification: 'KYC Verification',
  ProductInquiry: 'Product Inquiry',
  BillingOrFees: 'Billing or Fees',
  General: 'General',
}

const STATUS_LABELS: Record<TicketStatus, string> = {
  Open: 'Open',
  InProgress: 'In Progress',
  WaitingOnCustomer: 'Waiting on Customer',
  Resolved: 'Resolved',
  Closed: 'Closed',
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

export function SupportTicketsPage() {
  const navigate = useNavigate()

  const [tickets, setTickets] = useState<SupportTicketListItem[]>([])
  const [applications, setApplications] = useState<ProductApplication[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  const [modalOpen, setModalOpen] = useState(false)
  const [subject, setSubject] = useState('')
  const [category, setCategory] = useState<TicketCategory>('ApplicationStatus')
  const [productApplicationId, setProductApplicationId] = useState('')
  const [message, setMessage] = useState('')
  const [submitError, setSubmitError] = useState('')
  const [submitting, setSubmitting] = useState(false)

  const loadData = useCallback(async () => {
    const [ticketList, apps] = await Promise.all([
      ticketsApi.mine(),
      applicationsApi.mine().catch(() => []),
    ])
    setTickets(ticketList)
    setApplications(apps)
  }, [])

  useEffect(() => {
    let cancelled = false
    setLoading(true)
    loadData()
      .catch((err) => {
        if (!cancelled) {
          setError(err instanceof ApiError ? err.detail : 'Unable to load support tickets.')
        }
      })
      .finally(() => {
        if (!cancelled) setLoading(false)
      })
    return () => {
      cancelled = true
    }
  }, [loadData])

  const openModal = () => {
    setSubject('')
    setCategory('ApplicationStatus')
    setProductApplicationId('')
    setMessage('')
    setSubmitError('')
    setModalOpen(true)
  }

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault()
    setSubmitError('')

    if (!subject.trim()) {
      setSubmitError('Subject is required.')
      return
    }
    if (!message.trim()) {
      setSubmitError('Describe your question or issue before submitting.')
      return
    }

    setSubmitting(true)
    try {
      const created = await ticketsApi.create({
        subject: subject.trim(),
        category,
        message: message.trim(),
        productApplicationId: productApplicationId || null,
      })
      setModalOpen(false)
      navigate(`/support/${created.id}`)
    } catch (err) {
      setSubmitError(err instanceof ApiError ? err.detail : 'Unable to create support request.')
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <div className="app-shell">
      <Header />

      <main className="main-container">
        <div className="page-header">
          <div>
            <h1 className="page-title">Customer Support</h1>
            <p className="page-subtitle">
              Open a support inquiry or reply to an existing case with our banking team.
            </p>
          </div>

          <button type="button" className="primary-button" onClick={openModal}>
            <IconMessagePlus size={15} stroke={1.5} />
            <span>New Support Request</span>
          </button>
        </div>

        {loading && (
          <div className="surface-card">
            <span className="muted-text">Loading support tickets...</span>
          </div>
        )}

        {error && (
          <div className="alert alert-error" role="alert">
            <IconAlertCircle size={16} stroke={1.5} />
            <span>{error}</span>
          </div>
        )}

        {!loading && !error && tickets.length === 0 && (
          <div className="surface-card empty-state">
            <p className="muted-text" style={{ margin: '0 0 12px 0' }}>
              You have no support requests yet.
            </p>
            <button type="button" className="secondary-button" onClick={openModal}>
              Create your first support request
            </button>
          </div>
        )}

        {!loading && !error && tickets.length > 0 && (
          <div className="surface-card table-card">
            <table className="data-table">
              <thead>
                <tr>
                  <th>Ticket</th>
                  <th>Subject</th>
                  <th>Category</th>
                  <th>Status</th>
                  <th>Last Updated</th>
                  <th aria-label="Open" />
                </tr>
              </thead>
              <tbody>
                {tickets.map((t) => (
                  <tr
                    key={t.id}
                    className="clickable-row"
                    onClick={() => navigate(`/support/${t.id}`)}
                  >
                    <td className="mono tabular-nums">{t.ticketNumber}</td>
                    <td>
                      <div className="table-primary-text">{t.subject}</div>
                      {t.applicationReferenceNumber && (
                        <div className="table-secondary-text mono tabular-nums">
                          App: {t.applicationReferenceNumber}
                        </div>
                      )}
                    </td>
                    <td>{CATEGORY_LABELS[t.category] ?? t.category}</td>
                    <td>
                      <span className={`status-badge ticket-status-${t.status.toLowerCase()}`}>
                        {STATUS_LABELS[t.status] ?? t.status}
                      </span>
                    </td>
                    <td className="tabular-nums">{formatDateTime(t.updatedAt)}</td>
                    <td style={{ textAlign: 'right' }}>
                      <IconChevronRight size={16} stroke={1.5} className="muted-text" />
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </main>

      {modalOpen && (
        <div
          className="modal-backdrop"
          role="dialog"
          aria-modal="true"
          aria-labelledby="new-ticket-title"
        >
          <div className="modal-card">
            <div className="modal-header">
              <div>
                <h2 id="new-ticket-title" className="modal-title">
                  New Support Request
                </h2>
                <p className="modal-subtitle">
                  Provide details so a Crestline support specialist can assist you.
                </p>
              </div>
              <button
                type="button"
                className="icon-button"
                onClick={() => !submitting && setModalOpen(false)}
                aria-label="Close modal"
              >
                <IconX size={18} stroke={1.5} />
              </button>
            </div>

            {submitError && (
              <div className="alert alert-error" role="alert">
                <IconAlertCircle size={16} stroke={1.5} />
                <span>{submitError}</span>
              </div>
            )}

            <form className="form-stack" onSubmit={handleSubmit} noValidate>
              <div className="field">
                <label htmlFor="ticket-subject">Subject</label>
                <input
                  id="ticket-subject"
                  type="text"
                  maxLength={200}
                  value={subject}
                  onChange={(e) => setSubject(e.target.value)}
                  placeholder="Brief summary of your question"
                  required
                />
              </div>

              <div className="field">
                <label htmlFor="ticket-category">Category</label>
                <select
                  id="ticket-category"
                  value={category}
                  onChange={(e) => setCategory(e.target.value as TicketCategory)}
                >
                  {CATEGORY_OPTIONS.map((opt) => (
                    <option key={opt.value} value={opt.value}>
                      {opt.label}
                    </option>
                  ))}
                </select>
              </div>

              <div className="field">
                <label htmlFor="ticket-app">Related application (optional)</label>
                <select
                  id="ticket-app"
                  value={productApplicationId}
                  onChange={(e) => setProductApplicationId(e.target.value)}
                >
                  <option value="">Not linked to an application</option>
                  {applications.map((app) => (
                    <option key={app.id} value={app.id}>
                      {app.referenceNumber} - {app.productName}
                    </option>
                  ))}
                </select>
              </div>

              <div className="field">
                <label htmlFor="ticket-message">Message</label>
                <textarea
                  id="ticket-message"
                  rows={4}
                  maxLength={4000}
                  value={message}
                  onChange={(e) => setMessage(e.target.value)}
                  placeholder="Describe your request or issue"
                  required
                />
              </div>

              <div className="modal-actions">
                <button
                  type="button"
                  className="secondary-button"
                  onClick={() => setModalOpen(false)}
                  disabled={submitting}
                >
                  Cancel
                </button>
                <button type="submit" className="primary-button" disabled={submitting}>
                  <span>{submitting ? 'Submitting...' : 'Submit request'}</span>
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  )
}
