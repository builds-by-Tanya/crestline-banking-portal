import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react'
import { Link, Navigate, useNavigate, useParams } from 'react-router-dom'
import {
  IconActivity,
  IconAlertCircle,
  IconArrowLeft,
  IconArrowUpRight,
  IconCheck,
  IconChecklist,
  IconFileText,
  IconMessageForward,
  IconRefresh,
  IconSend,
} from '@tabler/icons-react'
import { Header } from '../components/Header'
import { PillButton } from '../components/PillButton'
import { useAuth } from '../context/AuthContext'
import { supportDeskApi, ticketsApi } from '../lib/api'
import { formatINR } from '../lib/currency'
import { formatIndianDateTime, formatIndianPhone } from '../lib/formatters'
import {
  ApiError,
  type ResponseTone,
  type SupportTicketDetail,
  type TicketPriority,
  type TicketStatus,
} from '../types/api'

const STATUS_OPTIONS: Array<{ value: TicketStatus; label: string }> = [
  { value: 'Open', label: 'Open' },
  { value: 'InProgress', label: 'In Progress' },
  { value: 'WaitingOnCustomer', label: 'Waiting on Customer' },
  { value: 'Resolved', label: 'Resolved' },
  { value: 'Closed', label: 'Closed' },
]

const PRIORITY_OPTIONS: TicketPriority[] = ['Low', 'Normal', 'High', 'Urgent']

const TONE_OPTIONS: Array<{ value: ResponseTone; label: string }> = [
  { value: 'Standard', label: 'Standard' },
  { value: 'Concise', label: 'Concise' },
  { value: 'DeEscalation', label: 'De-escalation' },
]

function formatPercent(score: number): string {
  return `${(score * 100).toFixed(1)}%`
}

export function SupportDeskDetailPage() {
  const { id } = useParams<{ id: string }>()
  const { user } = useAuth()
  const navigate = useNavigate()
  const replyTextareaRef = useRef<HTMLTextAreaElement | null>(null)
  const isStaff = user?.role === 'SupportAgent' || user?.role === 'Admin'

  const [ticket, setTicket] = useState<SupportTicketDetail | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  const [replyBody, setReplyBody] = useState('')
  const [isInternalNote, setIsInternalNote] = useState(false)
  const [replyError, setReplyError] = useState('')
  const [sending, setSending] = useState(false)
  const [updatingMeta, setUpdatingMeta] = useState(false)

  const [selectedTone, setSelectedTone] = useState<ResponseTone>('Standard')
  const [analyzing, setAnalyzing] = useState(false)
  const [regeneratingDraft, setRegeneratingDraft] = useState(false)
  const [aiError, setAiError] = useState('')
  const [insertedDraft, setInsertedDraft] = useState(false)

  const loadTicket = useCallback(async () => {
    if (!id) return
    const res = await supportDeskApi.getTicket(id)
    setTicket(res)
    if (res.latestAnalysis?.responseTone) {
      setSelectedTone(res.latestAnalysis.responseTone)
    }
  }, [id])

  useEffect(() => {
    if (!isStaff || !id) return
    let cancelled = false
    setLoading(true)
    setError('')
    loadTicket()
      .catch((err) => {
        if (!cancelled) {
          setError(err instanceof ApiError ? err.detail : 'Unable to load support case.')
        }
      })
      .finally(() => {
        if (!cancelled) setLoading(false)
      })
    return () => {
      cancelled = true
    }
  }, [isStaff, id, loadTicket])

  if (user && !isStaff) {
    return <Navigate to="/support" replace />
  }

  const handleMetaUpdate = async (patch: {
    status?: TicketStatus
    priority?: TicketPriority
  }) => {
    if (!id) return
    setUpdatingMeta(true)
    setError('')
    try {
      const updated = await supportDeskApi.updateTicket(id, patch)
      setTicket(updated)
    } catch (err) {
      setError(err instanceof ApiError ? err.detail : 'Unable to update ticket fields.')
    } finally {
      setUpdatingMeta(false)
    }
  }

  const handleSendReply = async (event: FormEvent) => {
    event.preventDefault()
    if (!id || !replyBody.trim()) {
      setReplyError('Enter a message before sending.')
      return
    }

    setReplyError('')
    setSending(true)
    try {
      await ticketsApi.reply(id, replyBody.trim(), isInternalNote)
      setReplyBody('')
      setIsInternalNote(false)
      await loadTicket()
    } catch (err) {
      setReplyError(err instanceof ApiError ? err.detail : 'Unable to send reply.')
    } finally {
      setSending(false)
    }
  }

  const handleAnalyze = async () => {
    if (!id) return
    setAiError('')
    setAnalyzing(true)
    try {
      const analysis = await supportDeskApi.analyze(id, selectedTone)
      setTicket((prev) => (prev ? { ...prev, latestAnalysis: analysis } : prev))
    } catch (err) {
      setAiError(err instanceof ApiError ? err.detail : 'Ticket analysis failed.')
    } finally {
      setAnalyzing(false)
    }
  }

  const handleRegenerateDraft = async (tone: ResponseTone) => {
    setSelectedTone(tone)
    if (!id || !ticket?.latestAnalysis) return
    setAiError('')
    setRegeneratingDraft(true)
    try {
      const updated = await supportDeskApi.suggestReply(id, tone)
      setTicket((prev) => (prev ? { ...prev, latestAnalysis: updated } : prev))
    } catch (err) {
      setAiError(err instanceof ApiError ? err.detail : 'Unable to regenerate response draft.')
    } finally {
      setRegeneratingDraft(false)
    }
  }

  const handleInsertIntoReply = () => {
    if (!ticket?.latestAnalysis) return
    setReplyBody(ticket.latestAnalysis.suggestedResponse)
    setIsInternalNote(false)
    setInsertedDraft(true)
    replyTextareaRef.current?.focus()
    window.setTimeout(() => setInsertedDraft(false), 2000)
  }

  const renderActionControl = (actionType: string) => {
    if (!ticket) return null

    if (
      actionType === 'ReviewApplication' ||
      actionType === 'VerifyKyc' ||
      actionType === 'RequestDocument'
    ) {
      const route = ticket.productApplicationId
        ? `/review/${ticket.productApplicationId}`
        : '/review'
      return (
        <button
          type="button"
          className="secondary-button"
          onClick={() => navigate(route)}
        >
          <span>Open Underwriting Review</span>
          <IconArrowUpRight size={14} stroke={1.5} />
        </button>
      )
    }

    if (actionType === 'EscalatePriority' || actionType === 'EscalateUnderwriting') {
      const alreadyUrgent = ticket.priority === 'Urgent'
      return (
        <button
          type="button"
          className="secondary-button"
          disabled={updatingMeta || alreadyUrgent}
          onClick={() => void handleMetaUpdate({ priority: 'Urgent' })}
        >
          <span>{alreadyUrgent ? 'Priority is Urgent' : 'Set Urgent Priority'}</span>
        </button>
      )
    }

    if (actionType === 'UpdateStatus') {
      const alreadyWaiting = ticket.status === 'WaitingOnCustomer'
      return (
        <button
          type="button"
          className="secondary-button"
          disabled={updatingMeta || alreadyWaiting}
          onClick={() => void handleMetaUpdate({ status: 'WaitingOnCustomer' })}
        >
          <span>
            {alreadyWaiting ? 'Waiting on Customer' : 'Mark Waiting on Customer'}
          </span>
        </button>
      )
    }

    return null
  }

  const analysis = ticket?.latestAnalysis

  return (
    <div className="app-shell">
      <Header />

      <main className="main-container main-container-wide">
        <div className="back-row">
          <Link to="/support-desk" className="secondary-button link-button">
            <IconArrowLeft size={15} stroke={1.5} />
            <span>Back to support queue</span>
          </Link>
        </div>

        {loading && (
          <div className="surface-card">
            <span className="muted-text">Loading support case...</span>
          </div>
        )}

        {error && (
          <div className="alert alert-error" role="alert">
            <IconAlertCircle size={16} stroke={1.5} />
            <span>{error}</span>
          </div>
        )}

        {!loading && !error && ticket && (
          <div className="workbench-layout">
            {/* Left Column (~60%): Case Thread & Reply Composer */}
            <div className="detail-stack">
              <section className="surface-card">
                <div className="detail-header-row">
                  <div>
                    <div className="detail-ref mono tabular-nums">
                      {ticket.ticketNumber} &middot; {ticket.category}
                    </div>
                    <h1 className="page-title" style={{ marginTop: 4 }}>
                      {ticket.subject}
                    </h1>
                  </div>

                  <div className="workbench-controls">
                    <div className="inline-select-group">
                      <label htmlFor="case-status">Status</label>
                      <select
                        id="case-status"
                        value={ticket.status}
                        disabled={updatingMeta}
                        onChange={(e) =>
                          void handleMetaUpdate({ status: e.target.value as TicketStatus })
                        }
                      >
                        {STATUS_OPTIONS.map((opt) => (
                          <option key={opt.value} value={opt.value}>
                            {opt.label}
                          </option>
                        ))}
                      </select>
                    </div>

                    <div className="inline-select-group">
                      <label htmlFor="case-priority">Priority</label>
                      <select
                        id="case-priority"
                        value={ticket.priority}
                        disabled={updatingMeta}
                        onChange={(e) =>
                          void handleMetaUpdate({
                            priority: e.target.value as TicketPriority,
                          })
                        }
                      >
                        {PRIORITY_OPTIONS.map((p) => (
                          <option key={p} value={p}>
                            {p}
                          </option>
                        ))}
                      </select>
                    </div>
                  </div>
                </div>

                <div className="customer-context-bar">
                  <div>
                    <span className="context-label">Customer:</span>{' '}
                    <strong>{ticket.customerName}</strong> ({ticket.customerEmail})
                    {ticket.customerPhoneNumber && (
                      <span className="tabular-nums muted-text">
                        {' '}
                        &middot; {formatIndianPhone(ticket.customerPhoneNumber)}
                      </span>
                    )}
                  </div>
                  <div className="context-badges">
                    <span
                      className={`status-badge status-${ticket.customerKycStatus.toLowerCase()}`}
                    >
                      KYC: {ticket.customerKycStatus}
                    </span>
                    {ticket.productApplicationId && ticket.applicationReferenceNumber && (
                      <Link
                        to={`/review/${ticket.productApplicationId}`}
                        className="secondary-button link-button mono tabular-nums"
                      >
                        <span>
                          {ticket.applicationReferenceNumber}
                          {ticket.applicationRequestedAmount !== null &&
                            ` (${formatINR(ticket.applicationRequestedAmount)})`}
                        </span>
                        <IconArrowUpRight size={14} stroke={1.5} />
                      </Link>
                    )}
                  </div>
                </div>
              </section>

              <section className="surface-card">
                <h2 className="card-title">Case Thread</h2>

                <div className="message-thread">
                  {ticket.messages.map((msg) => {
                    const isCustomer = msg.senderRole === 'Customer'
                    const messageClass = msg.isInternalNote
                      ? 'internal-note'
                      : isCustomer
                        ? 'from-customer'
                        : 'from-agent'

                    return (
                      <div key={msg.id} className={`thread-message ${messageClass}`}>
                        <div className="thread-message-meta">
                          <div className="thread-sender-row">
                            <span className="thread-sender">
                              {msg.senderName} ({msg.senderRole})
                            </span>
                            {msg.isInternalNote && (
                              <span className="internal-note-tag">Internal Note</span>
                            )}
                          </div>
                          <span className="thread-time tabular-nums">
                            {formatIndianDateTime(msg.createdAt)}
                          </span>
                        </div>
                        <div className="thread-message-body">{msg.body}</div>
                      </div>
                    )
                  })}
                </div>

                <form className="form-stack" style={{ marginTop: 20 }} onSubmit={handleSendReply}>
                  {replyError && (
                    <div className="alert alert-error" role="alert" style={{ marginBottom: 0 }}>
                      <IconAlertCircle size={16} stroke={1.5} />
                      <span>{replyError}</span>
                    </div>
                  )}

                  <div className="reply-mode-bar">
                    <label className="checkbox-toggle">
                      <input
                        type="checkbox"
                        checked={isInternalNote}
                        onChange={(e) => setIsInternalNote(e.target.checked)}
                      />
                      <span>Internal Note (hidden from customer)</span>
                    </label>
                  </div>

                  <div className="field">
                    <textarea
                      ref={replyTextareaRef}
                      id="agent-reply-box"
                      rows={5}
                      maxLength={4000}
                      value={replyBody}
                      onChange={(e) => setReplyBody(e.target.value)}
                      placeholder={
                        isInternalNote
                          ? 'Record an internal underwriting or escalation note'
                          : 'Write a reply to the customer'
                      }
                    />
                  </div>

                  <div className="form-actions">
                    <button type="submit" className="primary-button" disabled={sending}>
                      <IconSend size={15} stroke={1.5} />
                      <span>
                        {sending
                          ? 'Sending...'
                          : isInternalNote
                            ? 'Save Internal Note'
                            : 'Send Reply'}
                      </span>
                    </button>
                  </div>
                </form>
              </section>
            </div>

            {/* Right Column (~40%): Case Insights */}
            <aside className="surface-card insights-panel" aria-label="Case Insights">
              <div className="insights-header">
                <h2 className="card-title" style={{ margin: 0 }}>
                  Case Insights
                </h2>
                <button
                  type="button"
                  className="secondary-button"
                  disabled={analyzing}
                  onClick={() => void handleAnalyze()}
                >
                  <IconRefresh size={14} stroke={1.5} />
                  <span>
                    {analyzing
                      ? 'Analyzing...'
                      : analysis
                        ? 'Refresh Analysis'
                        : 'Analyze Ticket'}
                  </span>
                </button>
              </div>

              {aiError && (
                <div className="alert alert-error" role="alert" style={{ marginTop: 12 }}>
                  <IconAlertCircle size={16} stroke={1.5} />
                  <span>{aiError}</span>
                </div>
              )}

              {!analysis ? (
                <div className="insights-empty">
                  <p className="muted-text" style={{ margin: '0 0 14px 0' }}>
                    Run analysis to generate a ticket summary, score customer sentiment, draft a
                    policy-safe INR response, and inspect recommended next actions.
                  </p>
                  <PillButton
                    variant="primary"
                    fullWidth
                    disabled={analyzing}
                    onClick={() => void handleAnalyze()}
                  >
                    {analyzing ? 'Analyzing...' : 'Analyze Ticket'}
                  </PillButton>
                </div>
              ) : (
                <div className="insights-sections">
                  {/* 1. Ticket Summary */}
                  <div className="insight-section">
                    <div className="insight-section-title">
                      <IconFileText size={15} stroke={1.5} />
                      <span>Ticket Summary</span>
                    </div>
                    <p className="insight-summary">{analysis.summary}</p>
                  </div>

                  {/* 2. Sentiment Analysis */}
                  <div className="insight-section">
                    <div className="insight-section-header">
                      <div className="insight-section-title">
                        <IconActivity size={15} stroke={1.5} />
                        <span>Sentiment Analysis</span>
                      </div>
                      <span
                        className={`sentiment-pill sentiment-${analysis.sentiment.toLowerCase()}`}
                      >
                        <IconActivity size={13} stroke={1.5} />
                        <span>{analysis.sentiment}</span>
                      </span>
                    </div>

                    <div className="sentiment-bars">
                      {[
                        { label: 'Negative', score: analysis.negativeScore, cls: 'bar-neg' },
                        { label: 'Neutral', score: analysis.neutralScore, cls: 'bar-neu' },
                        { label: 'Positive', score: analysis.positiveScore, cls: 'bar-pos' },
                        { label: 'Mixed', score: analysis.mixedScore, cls: 'bar-mix' },
                      ].map((row) => (
                        <div key={row.label} className="sentiment-bar-row">
                          <span className="sentiment-bar-label">{row.label}</span>
                          <div className="sentiment-bar-track">
                            <div
                              className={`sentiment-bar-fill ${row.cls}`}
                              style={{ width: `${Math.min(100, Math.max(0, row.score * 100))}%` }}
                            />
                          </div>
                          <span className="sentiment-bar-val tabular-nums">
                            {formatPercent(row.score)}
                          </span>
                        </div>
                      ))}
                    </div>
                  </div>

                  {/* 3. Suggested Response */}
                  <div className="insight-section">
                    <div className="insight-section-header">
                      <div className="insight-section-title">
                        <IconMessageForward size={15} stroke={1.5} />
                        <span>Suggested Response</span>
                      </div>
                      <button
                        type="button"
                        className="text-link-button"
                        disabled={regeneratingDraft || analyzing}
                        onClick={() => void handleRegenerateDraft(selectedTone)}
                      >
                        {regeneratingDraft ? 'Drafting...' : 'Regenerate Draft'}
                      </button>
                    </div>

                    <div className="tone-pills" role="group" aria-label="Response tone">
                      {TONE_OPTIONS.map((tone) => (
                        <button
                          key={tone.value}
                          type="button"
                          disabled={regeneratingDraft || analyzing}
                          className={`tone-pill ${selectedTone === tone.value ? 'active' : ''}`}
                          onClick={() => void handleRegenerateDraft(tone.value)}
                        >
                          {tone.label}
                        </button>
                      ))}
                    </div>

                    <div className="draft-preview">
                      {regeneratingDraft ? 'Regenerating draft...' : analysis.suggestedResponse}
                    </div>

                    <button
                      type="button"
                      className="primary-button full-width"
                      style={{ marginTop: 10 }}
                      onClick={handleInsertIntoReply}
                    >
                      {insertedDraft ? (
                        <IconCheck size={15} stroke={1.5} />
                      ) : (
                        <IconMessageForward size={15} stroke={1.5} />
                      )}
                      <span>
                        {insertedDraft ? 'Inserted into Reply' : 'Insert into Reply'}
                      </span>
                    </button>
                  </div>

                  {/* 4. Next-Best Actions */}
                  <div className="insight-section">
                    <div className="insight-section-title">
                      <IconChecklist size={15} stroke={1.5} />
                      <span>Next-Best Actions</span>
                    </div>

                    <ul className="nba-list">
                      {analysis.nextBestActions.map((action, idx) => {
                        const actionControl = renderActionControl(action.actionType)
                        return (
                          <li key={`${action.title}-${idx}`} className="nba-item">
                            <div className="nba-top">
                              <span className="nba-title">{action.title}</span>
                              <span
                                className={`priority-tag priority-${action.priority.toLowerCase()}`}
                              >
                                {action.priority}
                              </span>
                            </div>
                            <p className="nba-rationale">{action.rationale}</p>
                            {actionControl && (
                              <div className="action-row-inline">{actionControl}</div>
                            )}
                          </li>
                        )
                      })}
                    </ul>
                  </div>

                  <div className="insights-footer tabular-nums">
                    <span>Analyzed {formatIndianDateTime(analysis.analyzedAt)}</span>
                    <span>
                      {analysis.modelProvider === 'local-fallback'
                        ? 'VADER NLP + Local Rule Engine'
                        : analysis.modelProvider}
                    </span>
                  </div>
                </div>
              )}
            </aside>
          </div>
        )}
      </main>
    </div>
  )
}
