import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { Navigate } from 'react-router-dom'
import { IconActivity, IconAlertCircle, IconSearch } from '@tabler/icons-react'
import { Header } from '../components/Header'
import { PillButton } from '../components/PillButton'
import { useAuth } from '../context/AuthContext'
import { supportDeskApi } from '../lib/api'
import { formatIndianNumber, formatIndianShortDateTime } from '../lib/formatters'
import {
  ApiError,
  type SentimentLabel,
  type SupportTicketListItem,
  type TicketStatus,
} from '../types/api'

const STATUS_TABS: Array<{ label: string; value: TicketStatus | 'All' }> = [
  { label: 'All', value: 'All' },
  { label: 'Open', value: 'Open' },
  { label: 'In Progress', value: 'InProgress' },
  { label: 'Waiting on Customer', value: 'WaitingOnCustomer' },
  { label: 'Resolved', value: 'Resolved' },
]

const STATUS_LABELS: Record<TicketStatus, string> = {
  Open: 'Open',
  InProgress: 'In Progress',
  WaitingOnCustomer: 'Waiting on Customer',
  Resolved: 'Resolved',
  Closed: 'Closed',
}

function formatDateTime(iso: string): string {
  return formatIndianShortDateTime(iso)
}

export function SupportDeskPage() {
  const { user } = useAuth()
  const isStaff = user?.role === 'SupportAgent' || user?.role === 'Admin'

  const [statusFilter, setStatusFilter] = useState<TicketStatus | 'All'>('All')
  const [sentimentFilter, setSentimentFilter] = useState<SentimentLabel | ''>('')
  const [searchInput, setSearchInput] = useState('')
  const [appliedSearch, setAppliedSearch] = useState('')

  const [tickets, setTickets] = useState<SupportTicketListItem[]>([])
  const [allTickets, setAllTickets] = useState<SupportTicketListItem[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  const loadTickets = useCallback(async () => {
    setLoading(true)
    setError('')
    try {
      const hasFilters =
        statusFilter !== 'All' || Boolean(sentimentFilter) || Boolean(appliedSearch.trim())
      const [filteredItems, fullItems] = await Promise.all([
        supportDeskApi.listTickets({
          status: statusFilter === 'All' ? undefined : statusFilter,
          sentiment: sentimentFilter || undefined,
          search: appliedSearch || undefined,
        }),
        hasFilters ? supportDeskApi.listTickets() : Promise.resolve(null),
      ])
      setTickets(filteredItems)
      setAllTickets(fullItems ?? filteredItems)
    } catch (err) {
      setError(err instanceof ApiError ? err.detail : 'Unable to load support queue.')
    } finally {
      setLoading(false)
    }
  }, [statusFilter, sentimentFilter, appliedSearch])

  useEffect(() => {
    if (isStaff) {
      void loadTickets()
    }
  }, [isStaff, loadTickets])

  if (user && !isStaff) {
    return <Navigate to="/support" replace />
  }

  const handleSearchSubmit = (event: FormEvent) => {
    event.preventDefault()
    setAppliedSearch(searchInput)
  }

  const openCasesCount = allTickets.filter(
    (t) => t.status === 'Open' || t.status === 'InProgress' || t.status === 'WaitingOnCustomer',
  ).length
  const urgentHighCount = allTickets.filter(
    (t) =>
      (t.priority === 'Urgent' || t.priority === 'High') &&
      t.status !== 'Resolved' &&
      t.status !== 'Closed',
  ).length
  const negativeSentimentCount = allTickets.filter(
    (t) => t.latestSentiment === 'Negative',
  ).length
  const resolvedCount = allTickets.filter(
    (t) => t.status === 'Resolved' || t.status === 'Closed',
  ).length

  return (
    <div className="app-shell">
      <Header />

      <main className="main-container main-container-wide">
        <div className="page-header">
          <div>
            <h1 className="page-title">Internal Support Desk</h1>
            <p className="page-subtitle">
              Manage customer support cases, sentiment triage, and drafted responses.
            </p>
          </div>
        </div>

        {!loading && !error && (
          <div className="kpi-strip kpi-strip-4" aria-label="Support desk queue metrics">
            <div className="kpi-card">
              <span className="kpi-label">Open Cases</span>
              <span className="kpi-value kpi-value-lime tabular-nums">
                {formatIndianNumber(openCasesCount)}
              </span>
              <div className="kpi-foot">
                <span>Active customer threads</span>
              </div>
            </div>

            <div className="kpi-card">
              <span className="kpi-label">Urgent / High Priority</span>
              <span className="kpi-value kpi-value-warn tabular-nums">
                {formatIndianNumber(urgentHighCount)}
              </span>
              <div className="kpi-foot">
                <span>Needs immediate triage</span>
              </div>
            </div>

            <div className="kpi-card">
              <span className="kpi-label">Negative Sentiment Alerts</span>
              <span className="kpi-value kpi-value-err tabular-nums">
                {formatIndianNumber(negativeSentimentCount)}
              </span>
              <div className="kpi-foot">
                <span>Flagged by NLP sentiment triage</span>
              </div>
            </div>

            <div className="kpi-card">
              <span className="kpi-label">Resolved</span>
              <span className="kpi-value kpi-value-ok tabular-nums">
                {formatIndianNumber(resolvedCount)}
              </span>
              <div className="kpi-foot">
                <span>Resolved or closed</span>
              </div>
            </div>
          </div>
        )}

        <div className="review-toolbar">
          <div className="filter-tabs" style={{ marginBottom: 0 }} role="tablist">
            {STATUS_TABS.map((tab) => (
              <button
                key={tab.value}
                type="button"
                role="tab"
                aria-selected={statusFilter === tab.value}
                className={`filter-tab ${statusFilter === tab.value ? 'active' : ''}`}
                onClick={() => setStatusFilter(tab.value)}
              >
                {tab.label}
              </button>
            ))}
          </div>

          <form className="search-form" onSubmit={handleSearchSubmit}>
            <select
              aria-label="Filter by sentiment"
              className="compact-select"
              value={sentimentFilter}
              onChange={(e) => setSentimentFilter(e.target.value as SentimentLabel | '')}
            >
              <option value="">All Sentiments</option>
              <option value="Negative">Negative</option>
              <option value="Mixed">Mixed</option>
              <option value="Neutral">Neutral</option>
              <option value="Positive">Positive</option>
            </select>

            <div className="search-input-wrap">
              <IconSearch size={15} stroke={1.5} className="search-icon" />
              <input
                type="search"
                value={searchInput}
                onChange={(e) => setSearchInput(e.target.value)}
                placeholder="Ticket #, subject, or email"
                aria-label="Search tickets"
              />
            </div>
            <button type="submit" className="secondary-button" style={{ height: 36 }}>
              Search
            </button>
          </form>
        </div>

        {loading && (
          <div className="surface-card">
            <span className="muted-text">Loading support queue...</span>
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
            <span className="muted-text">No support tickets match the current filters.</span>
          </div>
        )}

        {!loading && !error && tickets.length > 0 && (
          <div className="surface-card table-card">
            <table className="data-table">
              <thead>
                <tr>
                  <th>Ticket</th>
                  <th>Subject &amp; Customer</th>
                  <th>Priority</th>
                  <th>Sentiment</th>
                  <th>Status</th>
                  <th>Updated</th>
                  <th>Action</th>
                </tr>
              </thead>
              <tbody>
                {tickets.map((t) => (
                  <tr key={t.id}>
                    <td className="mono tabular-nums">{t.ticketNumber}</td>
                    <td>
                      <div className="table-primary-text">{t.subject}</div>
                      <div className="table-secondary-text">
                        {t.customerName} ({t.customerEmail})
                      </div>
                    </td>
                    <td>
                      <span className={`priority-tag priority-${t.priority.toLowerCase()}`}>
                        {t.priority}
                      </span>
                    </td>
                    <td>
                      {t.latestSentiment ? (
                        <span
                          className={`sentiment-pill sentiment-${t.latestSentiment.toLowerCase()}`}
                        >
                          <IconActivity size={13} stroke={1.5} />
                          <span>{t.latestSentiment}</span>
                        </span>
                      ) : (
                        <span className="muted-text" style={{ fontSize: 12 }}>
                          Not analyzed
                        </span>
                      )}
                    </td>
                    <td>
                      <span className={`status-badge ticket-status-${t.status.toLowerCase()}`}>
                        {STATUS_LABELS[t.status] ?? t.status}
                      </span>
                    </td>
                    <td className="tabular-nums">{formatDateTime(t.updatedAt)}</td>
                    <td>
                      <PillButton
                        variant="secondary"
                        to={`/support-desk/${t.id}`}
                        className="pill-btn-sm"
                      >
                        Open Case
                      </PillButton>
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
