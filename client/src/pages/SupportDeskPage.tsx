import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { Link, Navigate } from 'react-router-dom'
import { IconAlertCircle, IconSearch } from '@tabler/icons-react'
import { Header } from '../components/Header'
import { useAuth } from '../context/AuthContext'
import { supportDeskApi } from '../lib/api'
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
  const date = new Date(iso)
  if (Number.isNaN(date.getTime())) return iso
  return date.toLocaleString(undefined, {
    month: 'short',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
  })
}

export function SupportDeskPage() {
  const { user } = useAuth()
  const isStaff = user?.role === 'SupportAgent' || user?.role === 'Admin'

  const [statusFilter, setStatusFilter] = useState<TicketStatus | 'All'>('All')
  const [sentimentFilter, setSentimentFilter] = useState<SentimentLabel | ''>('')
  const [searchInput, setSearchInput] = useState('')
  const [appliedSearch, setAppliedSearch] = useState('')

  const [tickets, setTickets] = useState<SupportTicketListItem[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  const loadTickets = useCallback(async () => {
    setLoading(true)
    setError('')
    try {
      const items = await supportDeskApi.listTickets({
        status: statusFilter === 'All' ? undefined : statusFilter,
        sentiment: sentimentFilter || undefined,
        search: appliedSearch || undefined,
      })
      setTickets(items)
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

  return (
    <div className="app-shell">
      <Header />

      <main className="main-container">
        <div className="page-header">
          <div>
            <h1 className="page-title">Internal Support Desk</h1>
            <p className="page-subtitle">
              Manage customer support cases, sentiment triage, and drafted responses.
            </p>
          </div>
        </div>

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
                          {t.latestSentiment}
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
                      <Link
                        to={`/support-desk/${t.id}`}
                        className="secondary-button link-button"
                      >
                        Open Case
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
