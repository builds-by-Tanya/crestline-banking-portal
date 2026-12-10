import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { Link, Navigate, useNavigate, useParams } from 'react-router-dom'
import {
  IconAlertCircle,
  IconArrowLeft,
  IconCheck,
  IconChecklist,
  IconCopy,
  IconFileText,
  IconMessageForward,
  IconMoodNeutral,
  IconRefresh,
  IconSend,
} from '@tabler/icons-react'
import { Header } from '../components/Header'
import { useAuth } from '../context/AuthContext'
import { supportDeskApi, ticketsApi } from '../lib/api'
import {
  ApiError,
  type ResponseTone,
  type SentimentLabel,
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

function formatPercent(score: number): string {
  return `${(score * 100).toFixed(1)}%`
}

function renderSentimentIcon(sentiment: SentimentLabel) {
  if (sentiment === 'Positive') return <IconCheck size={14} stroke={1.5} />
  if (sentiment === 'Negative') return <IconAlertCircle size={14} stroke={1.5} />
  return <IconMoodNeutral size={14} stroke={1.5} />
}

export function SupportDeskDetailPage() {
  const { id } = useParams<{ id: string }>()
  const { user } = useAuth()
  const navigate = useNavigate()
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
  const [copiedDraft, setCopiedDraft] = useState(false)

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

  const handleToneChange = async (tone: ResponseTone) => {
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

  const handleCopyDraft = () => {
    if (!ticket?.latestAnalysis) return
    setReplyBody(ticket.latestAnalysis.suggestedResponse)
    setIsInternalNote(false)
    setCopiedDraft(true)
    window.setTimeout(() => setCopiedDraft(false), 2000)
  }

  const resolveActionRoute = (actionType: string): string | null => {
    if (!ticket) return null
    if (
      (actionType === 'ReviewApplication' || actionType === 'EscalateUnderwriting') &&
      ticket.productApplicationId
    ) {
      return `/review/${ticket.productApplicationId}`
    }
    if (actionType === 'VerifyKyc' || actionType === 'RequestDocument') {
      return ticket.productApplicationId
        ? `/review/${ticket.productApplicationId}`
        : '/review'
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
                        className="inline-link mono tabular-nums"
                        style={{ fontSize: 12.5 }}
                      >
                        Inspect {ticket.applicationReferenceNumber} ({ticket.applicationStatus})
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
                            {formatDateTime(msg.createdAt)}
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
                        ? 'Refresh'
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
                  <p className="muted-text" style={{ margin: '0 0 12px 0' }}>
                    Run analysis to summarize the conversation, score customer sentiment, draft a
                    reply, and review recommended next actions.
                  </p>
                  <button
                    type="button"
                    className="primary-button full-width"
                    disabled={analyzing}
                    onClick={() => void handleAnalyze()}
                  >
                    <IconRefresh size={15} stroke={1.5} />
                    <span>{analyzing ? 'Analyzing...' : 'Analyze Ticket'}</span>
                  </button>
                </div>
              ) : (
                <div className="insights-sections">
                  {/* 1. Summary */}
                  <div className="insight-section">
                    <div className="insight-section-title">
                      <IconFileText size={15} stroke={1.5} />
                      <span>Summary</span>
                    </div>
                    <p className="insight-summary">{analysis.summary}</p>
                  </div>

                  {/* 2. Customer Sentiment */}
                  <div className="insight-section">
                    <div className="insight-section-header">
                      <div className="insight-section-title">
                        <span>Customer Sentiment</span>
                      </div>
                      <span
                        className={`sentiment-pill sentiment-${analysis.sentiment.toLowerCase()}`}
                      >
                        {renderSentimentIcon(analysis.sentiment)}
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
                    </div>

                    <div className="tone-pills" role="group" aria-label="Response tone">
                      {TONE_OPTIONS.map((tone) => (
                        <button
                          key={tone.value}
                          type="button"
                          disabled={regeneratingDraft || analyzing}
                          className={`tone-pill ${selectedTone === tone.value ? 'active' : ''}`}
                          onClick={() => void handleToneChange(tone.value)}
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
                      className="secondary-button"
                      style={{ marginTop: 8, width: '100%', justifyContent: 'center' }}
                      onClick={handleCopyDraft}
                    >
                      <IconCopy size={14} stroke={1.5} />
                      <span>{copiedDraft ? 'Copied to Reply Box' : 'Copy to Reply Box'}</span>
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
                        const route = resolveActionRoute(action.actionType)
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
                            {route && (
                              <button
                                type="button"
                                className="text-link-button"
                                style={{ marginTop: 4, color: 'var(--color-accent)' }}
                                onClick={() => navigate(route)}
                              >
                                Open Application Review
                              </button>
                            )}
                          </li>
                        )
                      })}
                    </ul>
                  </div>

                  <div className="insights-footer tabular-nums">
                    <span>Analyzed {formatDateTime(analysis.analyzedAt)}</span>
                    <span>
                      {analysis.modelProvider === 'local-fallback'
                        ? 'Local Dev Fallback'
                        : 'AWS Bedrock & Comprehend'}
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
