import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { Link, useParams } from 'react-router-dom'
import {
  IconAlertCircle,
  IconArrowLeft,
  IconSend,
} from '@tabler/icons-react'
import { Header } from '../components/Header'
import { ticketsApi } from '../lib/api'
import {
  ApiError,
  type SupportTicketDetail,
  type TicketStatus,
} from '../types/api'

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

export function SupportTicketDetailPage() {
  const { id } = useParams<{ id: string }>()
  const [ticket, setTicket] = useState<SupportTicketDetail | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  const [replyBody, setReplyBody] = useState('')
  const [replyError, setReplyError] = useState('')
  const [sending, setSending] = useState(false)

  const loadTicket = useCallback(async () => {
    if (!id) return
    const detail = await ticketsApi.get(id)
    setTicket(detail)
  }, [id])

  useEffect(() => {
    if (!id) return
    let cancelled = false
    setLoading(true)
    loadTicket()
      .catch((err) => {
        if (!cancelled) {
          setError(err instanceof ApiError ? err.detail : 'Unable to load support ticket.')
        }
      })
      .finally(() => {
        if (!cancelled) setLoading(false)
      })
    return () => {
      cancelled = true
    }
  }, [id, loadTicket])

  const handleReply = async (event: FormEvent) => {
    event.preventDefault()
    if (!id || !replyBody.trim()) {
      setReplyError('Enter a reply message.')
      return
    }

    setReplyError('')
    setSending(true)
    try {
      await ticketsApi.reply(id, replyBody.trim(), false)
      setReplyBody('')
      await loadTicket()
    } catch (err) {
      setReplyError(err instanceof ApiError ? err.detail : 'Unable to send reply.')
    } finally {
      setSending(false)
    }
  }

  return (
    <div className="app-shell">
      <Header />

      <main className="main-container">
        <div className="back-row">
          <Link to="/support" className="secondary-button link-button">
            <IconArrowLeft size={15} stroke={1.5} />
            <span>Back to support tickets</span>
          </Link>
        </div>

        {loading && (
          <div className="surface-card">
            <span className="muted-text">Loading conversation...</span>
          </div>
        )}

        {error && (
          <div className="alert alert-error" role="alert">
            <IconAlertCircle size={16} stroke={1.5} />
            <span>{error}</span>
          </div>
        )}

        {!loading && !error && ticket && (
          <div className="detail-stack">
            <section className="surface-card">
              <div className="detail-header-row">
                <div>
                  <div className="detail-ref mono tabular-nums">{ticket.ticketNumber}</div>
                  <h1 className="page-title" style={{ marginTop: 4 }}>
                    {ticket.subject}
                  </h1>
                  <p className="page-subtitle">
                    {ticket.category} &middot; Opened{' '}
                    <span className="tabular-nums">{formatDateTime(ticket.createdAt)}</span>
                  </p>
                </div>

                <div className="detail-header-right">
                  <span className={`status-badge ticket-status-${ticket.status.toLowerCase()}`}>
                    {STATUS_LABELS[ticket.status] ?? ticket.status}
                  </span>
                  {ticket.applicationReferenceNumber && ticket.productApplicationId && (
                    <Link
                      to={`/applications/${ticket.productApplicationId}`}
                      className="inline-link mono tabular-nums"
                      style={{ fontSize: 12.5 }}
                    >
                      Application {ticket.applicationReferenceNumber}
                    </Link>
                  )}
                </div>
              </div>
            </section>

            <section className="surface-card">
              <h2 className="card-title">Conversation</h2>

              <div className="message-thread">
                {ticket.messages.map((msg) => {
                  const isCustomer = msg.senderRole === 'Customer'
                  return (
                    <div
                      key={msg.id}
                      className={`thread-message ${isCustomer ? 'from-customer' : 'from-agent'}`}
                    >
                      <div className="thread-message-meta">
                        <span className="thread-sender">
                          {msg.senderName} ({isCustomer ? 'Customer' : 'Crestline Support'})
                        </span>
                        <span className="thread-time tabular-nums">
                          {formatDateTime(msg.createdAt)}
                        </span>
                      </div>
                      <div className="thread-message-body">{msg.body}</div>
                    </div>
                  )
                })}
              </div>

              {ticket.status !== 'Closed' && (
                <form className="form-stack" style={{ marginTop: 20 }} onSubmit={handleReply}>
                  {replyError && (
                    <div className="alert alert-error" role="alert" style={{ marginBottom: 0 }}>
                      <IconAlertCircle size={16} stroke={1.5} />
                      <span>{replyError}</span>
                    </div>
                  )}

                  <div className="field">
                    <label htmlFor="customer-reply">Reply</label>
                    <textarea
                      id="customer-reply"
                      rows={3}
                      maxLength={4000}
                      value={replyBody}
                      onChange={(e) => setReplyBody(e.target.value)}
                      placeholder="Write a follow-up message"
                    />
                  </div>

                  <div className="form-actions">
                    <button type="submit" className="primary-button" disabled={sending}>
                      <IconSend size={15} stroke={1.5} />
                      <span>{sending ? 'Sending...' : 'Send Reply'}</span>
                    </button>
                  </div>
                </form>
              )}
            </section>
          </div>
        )}
      </main>
    </div>
  )
}
