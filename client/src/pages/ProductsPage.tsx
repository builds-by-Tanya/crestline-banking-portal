import { useEffect, useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import {
  IconAlertCircle,
  IconCheck,
  IconX,
} from '@tabler/icons-react'
import { Header } from '../components/Header'
import { PillButton } from '../components/PillButton'
import { applicationsApi, productsApi } from '../lib/api'
import { formatINR } from '../lib/currency'
import {
  ApiError,
  type BankingProduct,
  type ProductCategory,
} from '../types/api'

const CATEGORY_TABS: Array<{ label: string; value: ProductCategory | 'All' }> = [
  { label: 'All Products', value: 'All' },
  { label: 'Savings', value: 'SavingsAccount' },
  { label: 'Checking', value: 'CheckingAccount' },
  { label: 'Credit Cards', value: 'CreditCard' },
  { label: 'Personal Loans', value: 'PersonalLoan' },
  { label: 'Term Deposits', value: 'TermDeposit' },
]

const CATEGORY_LABELS: Record<ProductCategory, string> = {
  SavingsAccount: 'Savings Account',
  CheckingAccount: 'Checking Account',
  CreditCard: 'Credit Card',
  PersonalLoan: 'Personal Loan',
  TermDeposit: 'Term Deposit',
}

function formatMinIncome(amount: number): string {
  if (amount <= 0) return 'None'
  return formatINR(amount)
}

export function ProductsPage() {
  const navigate = useNavigate()

  const [selectedCategory, setSelectedCategory] = useState<ProductCategory | 'All'>('All')
  const [products, setProducts] = useState<BankingProduct[]>([])
  const [loading, setLoading] = useState(true)
  const [loadError, setLoadError] = useState('')

  const [activeProduct, setActiveProduct] = useState<BankingProduct | null>(null)
  const [requestedAmount, setRequestedAmount] = useState('')
  const [purpose, setPurpose] = useState('')
  const [submitError, setSubmitError] = useState('')
  const [needsProfileCompletion, setNeedsProfileCompletion] = useState(false)
  const [submitting, setSubmitting] = useState(false)

  useEffect(() => {
    let cancelled = false
    setLoading(true)
    setLoadError('')

    const categoryParam = selectedCategory === 'All' ? undefined : selectedCategory
    productsApi
      .list(categoryParam)
      .then((items) => {
        if (!cancelled) setProducts(items)
      })
      .catch((err) => {
        if (!cancelled) {
          setLoadError(
            err instanceof ApiError ? err.detail : 'Unable to load banking products.',
          )
        }
      })
      .finally(() => {
        if (!cancelled) setLoading(false)
      })

    return () => {
      cancelled = true
    }
  }, [selectedCategory])

  const openModal = (product: BankingProduct) => {
    setActiveProduct(product)
    setRequestedAmount('')
    setPurpose('')
    setSubmitError('')
    setNeedsProfileCompletion(false)
  }

  const closeModal = () => {
    if (submitting) return
    setActiveProduct(null)
  }

  const handleApplySubmit = async (event: FormEvent) => {
    event.preventDefault()
    if (!activeProduct) return

    setSubmitError('')
    setNeedsProfileCompletion(false)

    let parsedAmount: number | null = null
    if (activeProduct.requiresRequestedAmount) {
      const value = Number(requestedAmount)
      if (!requestedAmount.trim() || Number.isNaN(value) || value <= 0) {
        setSubmitError('Enter a requested amount greater than zero.')
        return
      }
      parsedAmount = value
    }

    if (purpose.trim().length > 500) {
      setSubmitError('Purpose cannot exceed 500 characters.')
      return
    }

    setSubmitting(true)
    try {
      await applicationsApi.create({
        bankingProductId: activeProduct.id,
        requestedAmount: parsedAmount,
        purpose: purpose.trim() || null,
      })
      setActiveProduct(null)
      navigate('/applications', {
        state: { createdProductName: activeProduct.name },
      })
    } catch (err) {
      if (err instanceof ApiError) {
        setSubmitError(err.detail)
        if (err.fieldErrors.Profile) {
          setNeedsProfileCompletion(true)
        }
      } else {
        setSubmitError('Unable to submit application.')
      }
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
            <h1 className="page-title">Banking Product Catalog</h1>
            <p className="page-subtitle">
              Select an account, card, or lending product to begin an application.
            </p>
          </div>
        </div>

        <div className="filter-tabs" role="tablist" aria-label="Product categories">
          {CATEGORY_TABS.map((tab) => (
            <button
              key={tab.value}
              type="button"
              role="tab"
              aria-selected={selectedCategory === tab.value}
              className={`filter-tab ${selectedCategory === tab.value ? 'active' : ''}`}
              onClick={() => setSelectedCategory(tab.value)}
            >
              {tab.label}
            </button>
          ))}
        </div>

        {loading && (
          <div className="surface-card">
            <span className="muted-text">Loading banking products...</span>
          </div>
        )}

        {loadError && (
          <div className="alert alert-error" role="alert">
            <IconAlertCircle size={16} stroke={1.5} />
            <span>{loadError}</span>
          </div>
        )}

        {!loading && !loadError && products.length === 0 && (
          <div className="surface-card">
            <span className="muted-text">No active products match this category.</span>
          </div>
        )}

        {!loading && !loadError && products.length > 0 && (
          <div className="product-grid">
            {products.map((product) => {
              const isFeatured =
                product.category === 'CreditCard' || product.category === 'TermDeposit'
              return (
                <article key={product.id} className="surface-card product-bento-card">
                  <div className={`product-accent-bar ${isFeatured ? 'featured' : ''}`} />

                  <div className="product-card-top">
                    <div className="product-title-row">
                      <h2 className="product-name">{product.name}</h2>
                      <div className="product-tags">
                        <span className="code-tag mono tabular-nums">{product.code}</span>
                        <span className="category-tag">
                          {CATEGORY_LABELS[product.category] ?? product.category}
                        </span>
                      </div>
                    </div>
                    <p className="product-description">{product.description}</p>
                    <p className="product-eligibility">{product.eligibilityNotes}</p>
                  </div>

                  <div className="product-metrics-bar">
                    <div className="product-metrics">
                      <div className="metric-block">
                        <span className="metric-label">Interest Rate (APR)</span>
                        <span className="metric-value-apr tabular-nums">
                          {product.interestRateApr.toFixed(2)}%
                        </span>
                      </div>
                      <div className="metric-block">
                        <span className="metric-label">Min. Annual Income</span>
                        <span className="metric-value tabular-nums">
                          {formatMinIncome(product.minAnnualIncome)}
                        </span>
                      </div>
                    </div>

                    <PillButton variant="primary" onClick={() => openModal(product)}>
                      Apply Now
                    </PillButton>
                  </div>
                </article>
              )
            })}
          </div>
        )}
      </main>

      {activeProduct && (
        <div
          className="modal-backdrop"
          role="dialog"
          aria-modal="true"
          aria-labelledby="apply-modal-title"
        >
          <div className="modal-card">
            <div className="modal-header">
              <div>
                <h2 id="apply-modal-title" className="modal-title">
                  Apply for {activeProduct.name}
                </h2>
                <p className="modal-subtitle">
                  <span className="mono tabular-nums">{activeProduct.code}</span> &middot;{' '}
                  <span className="tabular-nums">
                    {activeProduct.interestRateApr.toFixed(2)}% APR
                  </span>
                </p>
              </div>
              <button
                type="button"
                className="icon-button"
                onClick={closeModal}
                aria-label="Close application form"
              >
                <IconX size={18} stroke={1.5} />
              </button>
            </div>

            {submitError && (
              <div className="alert alert-error" role="alert">
                <IconAlertCircle size={16} stroke={1.5} />
                <div>
                  <span>{submitError}</span>
                  {needsProfileCompletion && (
                    <div style={{ marginTop: 6 }}>
                      <Link to="/profile" className="inline-link">
                        Update customer profile
                      </Link>
                    </div>
                  )}
                </div>
              </div>
            )}

            <form className="form-stack" onSubmit={handleApplySubmit} noValidate>
              {activeProduct.requiresRequestedAmount ? (
                <div className="field">
                  <label htmlFor="app-amount">Requested amount (INR)</label>
                  <div className="input-prefix-wrap">
                    <span className="input-prefix-symbol" aria-hidden="true">
                      ₹
                    </span>
                    <input
                      id="app-amount"
                      type="number"
                      min="1"
                      step="1000"
                      className="tabular-nums"
                      value={requestedAmount}
                      onChange={(e) => setRequestedAmount(e.target.value)}
                      placeholder="150000"
                      required
                    />
                  </div>
                </div>
              ) : (
                <div className="info-note">
                  <IconCheck size={15} stroke={1.5} />
                  <span>No initial credit limit or deposit amount is required to apply.</span>
                </div>
              )}

              <div className="field">
                <label htmlFor="app-purpose">Purpose (optional, max 500 characters)</label>
                <textarea
                  id="app-purpose"
                  rows={3}
                  maxLength={500}
                  value={purpose}
                  onChange={(e) => setPurpose(e.target.value)}
                  placeholder="Briefly describe how you plan to use this product"
                />
              </div>

              <div className="modal-actions">
                <button
                  type="button"
                  className="secondary-button"
                  onClick={closeModal}
                  disabled={submitting}
                >
                  Cancel
                </button>
                <button type="submit" className="primary-button" disabled={submitting}>
                  <span>{submitting ? 'Submitting...' : 'Submit application'}</span>
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  )
}
