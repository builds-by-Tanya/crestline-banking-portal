import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { Link, Navigate } from 'react-router-dom'
import { IconAlertCircle, IconSearch } from '@tabler/icons-react'
import { Header } from '../components/Header'
import { useAuth } from '../context/AuthContext'
import { reviewApi } from '../lib/api'
import {
  ApiError,
  type ApplicationStatus,
  type KycStatus,
  type ReviewApplicationListItem,
} from '../types/api'

const STATUS_TABS: Array<{ label: string; value: ApplicationStatus | 'All' }> = [
  { label: 'All', value: 'All' },
  { label: 'Submitted', value: 'Submitted' },
  { label: 'Under Review', value: 'UnderReview' },
  { label: 'Approved', value: 'Approved' },
  { label: 'Rejected', value: 'Rejected' },
]

const STATUS_LABELS: Record<ApplicationStatus, string> = {
  Submitted: 'Submitted',
  UnderReview: 'Under Review',
  Approved: 'Approved',
  Rejected: 'Rejected',
}

const KYC_LABELS: Record<KycStatus, string> = {
  NotSubmitted: 'Not Submitted',
  Pending: 'Pending',
  Verified: 'Verified',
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

export function ReviewQueuePage() {
  const { user } = useAuth()
  const isStaff = user?.role === 'Admin' || user?.role === 'SupportAgent'

  const [statusFilter, setStatusFilter] = useState<ApplicationStatus | 'All'>('All')
  const [searchInput, setSearchInput] = useState('')
  const [appliedSearch, setAppliedSearch] = useState('')
  const [items, setItems] = useState<ReviewApplicationListItem[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  const loadQueue = useCallback(async () => {
    setLoading(true)
    setError('')
    try {
      const statusParam = statusFilter === 'All' ? undefined : statusFilter
      const res = await reviewApi.listApplications(statusParam, appliedSearch)
      setItems(res)
    } catch (err) {
      setError(err instanceof ApiError ? err.detail : 'Unable to load review queue.')
    } finally {
      setLoading(false)
    }
  }, [statusFilter, appliedSearch])

  useEffect(() => {
    if (isStaff) {
      void loadQueue()
    }
  }, [isStaff, loadQueue])

  if (user && !isStaff) {
    return <Navigate to="/products" replace />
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
            <h1 className="page-title">Underwriting Review Queue</h1>
            <p className="page-subtitle">
              Inspect customer applications, verify KYC submissions, and record decisions.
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
            <div className="search-input-wrap">
              <IconSearch size={15} stroke={1.5} className="search-icon" />
              <input
                type="search"
                value={searchInput}
                onChange={(e) => setSearchInput(e.target.value)}
                placeholder="Search reference or email"
                aria-label="Search applications"
              />
            </div>
            <button type="submit" className="secondary-button" style={{ height: 36 }}>
              Search
            </button>
          </form>
        </div>

        {loading && (
          <div className="surface-card">
            <span className="muted-text">Loading underwriting queue...</span>
          </div>
        )}

        {error && (
          <div className="alert alert-error" role="alert">
            <IconAlertCircle size={16} stroke={1.5} />
            <span>{error}</span>
          </div>
        )}

        {!loading && !error && items.length === 0 && (
          <div className="surface-card empty-state">
            <span className="muted-text">No applications match the current filters.</span>
          </div>
        )}

        {!loading && !error && items.length > 0 && (
          <div className="surface-card table-card">
            <table className="data-table">
              <thead>
                <tr>
                  <th>Reference</th>
                  <th>Customer</th>
                  <th>Product</th>
                  <th>Amount</th>
                  <th>KYC</th>
                  <th>Status</th>
                  <th>Submitted</th>
                  <th>Action</th>
                </tr>
              </thead>
              <tbody>
                {items.map((item) => (
                  <tr key={item.id}>
                    <td className="mono tabular-nums">{item.referenceNumber}</td>
                    <td>
                      <div className="table-primary-text">{item.customerName}</div>
                      <div className="table-secondary-text">{item.customerEmail}</div>
                    </td>
                    <td>
                      <div className="table-primary-text">{item.productName}</div>
                      <div className="table-secondary-text mono">{item.productCode}</div>
                    </td>
                    <td className="tabular-nums">{formatAmount(item.requestedAmount)}</td>
                    <td>
                      <span className={`status-badge status-${item.customerKycStatus.toLowerCase()}`}>
                        {KYC_LABELS[item.customerKycStatus] ?? item.customerKycStatus}
                      </span>
                    </td>
                    <td>
                      <span className={`status-badge status-${item.status.toLowerCase()}`}>
                        {STATUS_LABELS[item.status] ?? item.status}
                      </span>
                    </td>
                    <td className="tabular-nums">{formatDate(item.submittedAt)}</td>
                    <td>
                      <Link
                        to={`/review/${item.id}`}
                        className="secondary-button link-button"
                      >
                        Inspect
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
