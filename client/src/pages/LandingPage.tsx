import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import {
  IconArrowUpRight,
  IconCheck,
  IconChecklist,
  IconClock,
  IconFileText,
  IconHeadset,
  IconLock,
  IconMailCheck,
  IconMessageForward,
  IconShieldLock,
  IconTimeline,
} from '@tabler/icons-react'
import crestlineMark from '../assets/crestline-mark.svg'
import { BankingCardFan } from '../components/BankingCardFan'
import { PillButton } from '../components/PillButton'
import { useAuth } from '../context/AuthContext'
import { API_BASE_URL, productsApi } from '../lib/api'
import { formatINR } from '../lib/currency'
import type { BankingProduct } from '../types/api'
import '../styles/landing.css'

interface ProductPreviewItem {
  code: string
  name: string
  categoryLabel: string
  aprText: string
}

const FALLBACK_PRODUCT_PREVIEWS: ProductPreviewItem[] = [
  {
    code: 'SAV-CORE',
    name: 'Core Savings Account',
    categoryLabel: 'Savings',
    aprText: '4.15% p.a.',
  },
  {
    code: 'TD-12M',
    name: '12-Month Fixed Deposit',
    categoryLabel: 'Term Deposit',
    aprText: '7.10% p.a.',
  },
  {
    code: 'CC-CASH',
    name: 'Crestline Cashback Card',
    categoryLabel: 'Credit Card',
    aprText: '18.99% APR',
  },
  {
    code: 'LN-PERS',
    name: 'Fixed-Rate Personal Loan',
    categoryLabel: 'Personal Loan',
    aprText: '10.49% APR',
  },
]

const CATEGORY_MAP: Record<string, string> = {
  SavingsAccount: 'Savings',
  CheckingAccount: 'Checking',
  CreditCard: 'Credit Card',
  PersonalLoan: 'Personal Loan',
  TermDeposit: 'Term Deposit',
}

export function LandingPage() {
  const { isAuthenticated, user } = useAuth()
  const [productPreviews, setProductPreviews] = useState<ProductPreviewItem[]>(
    FALLBACK_PRODUCT_PREVIEWS,
  )
  const [apiStatus, setApiStatus] = useState<'checking' | 'ok' | 'degraded'>('checking')

  const isStaff = user?.role === 'SupportAgent' || user?.role === 'Admin'
  const portalHref = !isAuthenticated
    ? '/login'
    : isStaff
      ? '/support-desk'
      : '/applications'

  useEffect(() => {
    let cancelled = false

    productsApi
      .list()
      .then((items: BankingProduct[]) => {
        if (cancelled || items.length === 0) return
        const mapped = items.slice(0, 4).map((p) => ({
          code: p.code,
          name: p.name,
          categoryLabel:
            p.minAnnualIncome > 0
              ? `${CATEGORY_MAP[p.category] ?? p.category} · Min ${formatINR(p.minAnnualIncome)}`
              : CATEGORY_MAP[p.category] ?? p.category,
          aprText: `${p.interestRateApr.toFixed(2)}% ${
            p.category === 'SavingsAccount' || p.category === 'TermDeposit' ? 'p.a.' : 'APR'
          }`,
        }))
        setProductPreviews(mapped)
      })
      .catch(() => {
        // Keep seeded defaults visible when unauthenticated or offline
      })

    fetch(`${API_BASE_URL}/api/health`)
      .then((res) => (res.ok ? res.json() : Promise.reject()))
      .then((data: { status?: string }) => {
        if (!cancelled) {
          setApiStatus(data.status === 'ok' ? 'ok' : 'degraded')
        }
      })
      .catch(() => {
        if (!cancelled) setApiStatus('degraded')
      })

    return () => {
      cancelled = true
    }
  }, [])

  return (
    <div className="landing-page">
      <header className="landing-header">
        <div className="landing-container landing-header-inner">
          <Link to="/" className="landing-brand">
            <img src={crestlineMark} alt="Crestline" className="landing-brand-mark" />
            <span className="font-display">Crestline</span>
          </Link>

          <nav className="landing-nav" aria-label="Landing navigation">
            <a href="#products" className="landing-nav-link">
              Products
            </a>
            <a href="#security" className="landing-nav-link">
              Security
            </a>
            <a href="#support-desk" className="landing-nav-link">
              Support Desk
            </a>
          </nav>

          <PillButton variant="secondary" to={portalHref}>
            {isAuthenticated ? 'Open Portal' : 'Launch Portal'}
          </PillButton>
        </div>
      </header>

      <main>
        <section className="landing-hero">
          <div className="landing-container">
            <div className="hero-top-grid">
              <h1 className="hero-display-top font-display" aria-label="Digital Banking">
                <span className="hero-word-digital">DIGITAL</span>
              </h1>

              <div className="hero-top-callout">
                <span className="hero-eyebrow">AWS-BACKED RETAIL CORE</span>
                <p>
                  Built for verified onboarding, underwriting clarity, and fast resolution across
                  every deposit, card, and lending workflow.
                </p>
              </div>
            </div>

            <div className="hero-visual-stage">
              <div className="hero-left-statement">
                <p className="hero-lead">
                  Direct product onboarding, encrypted KYC verification, and real-time application
                  tracking in one portal.
                </p>
                <div className="hero-cta-row">
                  <PillButton
                    variant="primary"
                    to={isAuthenticated ? portalHref : '/register'}
                  >
                    {isAuthenticated ? 'Open Portal' : 'Get Started'}
                  </PillButton>
                  {!isAuthenticated ? (
                    <Link to="/login" className="hero-signin-link">
                      Sign in
                    </Link>
                  ) : (
                    <Link to="/products" className="hero-signin-link">
                      Browse products
                    </Link>
                  )}
                </div>
              </div>

              <div className="hero-fan-wrap">
                <BankingCardFan />
              </div>

              <div className="hero-display-bottom font-display" aria-hidden="true">
                BANKING
              </div>
            </div>
          </div>

          <div className="capabilities-ribbon">
            <div className="landing-container capabilities-ribbon-inner">
              <div className="ribbon-item">
                <IconShieldLock size={18} stroke={1.75} />
                <span>Encrypted S3 KYC</span>
              </div>
              <div className="ribbon-item">
                <IconTimeline size={18} stroke={1.75} />
                <span>Instant Status Timeline</span>
              </div>
              <div className="ribbon-item">
                <IconMailCheck size={18} stroke={1.75} />
                <span>Automated SES Alerts</span>
              </div>
              <div className="ribbon-item">
                <IconHeadset size={18} stroke={1.75} />
                <span>Bedrock Support Desk</span>
              </div>
            </div>
          </div>
        </section>

        <section className="bento-section" id="products">
          <div className="landing-container">
            <div className="bento-header">
              <span className="bento-eyebrow">PLATFORM ARCHITECTURE</span>
              <h2 className="bento-heading font-display">
                Everything customers apply for and operations teams verify.
              </h2>
            </div>

            <div className="bento-grid">
              {/* Tall Left Card: Retail Product Catalog */}
              <article className="bento-card bento-card-tall">
                <div className="bento-card-head">
                  <span className="bento-kicker">RETAIL CATALOG</span>
                  <h3 className="bento-title font-display">
                    Transparent rates across savings, cards, and fixed lending.
                  </h3>
                  <p className="bento-copy">
                    Customers inspect eligibility rules, APR figures, and minimum income thresholds
                    before submitting an application.
                  </p>
                </div>

                <div className="bento-product-rows">
                  {productPreviews.map((item) => (
                    <Link
                      key={item.code}
                      to={isAuthenticated ? '/products' : '/register'}
                      className="bento-product-row"
                    >
                      <div>
                        <div className="bento-product-name">{item.name}</div>
                        <div className="bento-product-meta mono tabular-nums">
                          {item.code} &middot; {item.categoryLabel}
                        </div>
                      </div>
                      <div className="bento-product-right">
                        <span className="bento-product-apr tabular-nums">{item.aprText}</span>
                        <span className="bento-mini-arrow" aria-hidden="true">
                          <IconArrowUpRight size={14} stroke={1.75} />
                        </span>
                      </div>
                    </Link>
                  ))}
                </div>

                <div className="bento-card-foot">
                  <PillButton
                    variant="secondary"
                    to={isAuthenticated ? '/products' : '/register'}
                  >
                    Explore Catalog
                  </PillButton>
                </div>
              </article>

              {/* High-Contrast Inverted Lime Card: Encrypted Document Vault */}
              <article className="bento-card bento-card-lime" id="security">
                <div>
                  <div className="bento-lime-badge">
                    <IconLock size={15} stroke={1.75} />
                    <span>AMAZON S3 &middot; AES-256</span>
                  </div>
                  <h3 className="bento-title bento-title-lime font-display">
                    Encrypted Document Vault
                  </h3>
                  <p className="bento-copy bento-copy-lime">
                    Upload Passport, ID, or Address Proof with automated magic-byte checks and
                    private S3 storage. Files are served exclusively through 10-minute pre-signed
                    URLs.
                  </p>
                </div>

                <div className="bento-lime-footer">
                  <span className="bento-lime-meta tabular-nums">
                    PDF &middot; JPG &middot; PNG &middot; MAX 5 MB
                  </span>
                  <Link
                    to={isAuthenticated ? '/kyc' : '/login'}
                    className="bento-lime-link font-display"
                  >
                    <span>Open KYC Vault</span>
                    <IconArrowUpRight size={16} stroke={1.75} />
                  </Link>
                </div>
              </article>

              {/* Dark Matte Card: Real-Time Application Tracking */}
              <article className="bento-card">
                <div>
                  <span className="bento-kicker">UNDERWRITING VISIBILITY</span>
                  <h3 className="bento-title font-display">Real-Time Application Tracking</h3>
                  <p className="bento-copy">
                    Every status transition writes an immutable audit entry and triggers Amazon SES
                    and SNS decision alerts.
                  </p>
                </div>

                <div className="mini-rail" aria-label="Application status sequence">
                  <div className="mini-rail-step done">
                    <span className="mini-rail-dot">
                      <IconCheck size={12} stroke={2} />
                    </span>
                    <span>Submitted</span>
                  </div>
                  <div className="mini-rail-line done" />
                  <div className="mini-rail-step active">
                    <span className="mini-rail-dot">
                      <IconClock size={12} stroke={2} />
                    </span>
                    <span>Under Review</span>
                  </div>
                  <div className="mini-rail-line" />
                  <div className="mini-rail-step">
                    <span className="mini-rail-dot">
                      <IconCheck size={12} stroke={2} />
                    </span>
                    <span>Approved</span>
                  </div>
                </div>

                <div className="bento-card-foot">
                  <Link
                    to={isAuthenticated ? '/applications' : '/login'}
                    className="bento-inline-cta"
                  >
                    <span>View Applications</span>
                    <IconArrowUpRight size={15} stroke={1.75} />
                  </Link>
                </div>
              </article>

              {/* Wide Bottom-Right Card: Support Agent Workbench */}
              <article className="bento-card bento-card-wide" id="support-desk">
                <div className="bento-wide-split">
                  <div>
                    <span className="bento-kicker">INTERNAL OPERATIONS WORKBENCH</span>
                    <h3 className="bento-title font-display">Agent Support Workbench</h3>
                    <p className="bento-copy">
                      Structured case summaries, Amazon Comprehend sentiment scoring, tone-aware
                      response drafts, and operational next-best actions inside one case view.
                    </p>
                    <div className="bento-card-foot" style={{ marginTop: 20 }}>
                      <PillButton variant="secondary" to={isStaff ? '/support-desk' : '/login'}>
                        Open Support Desk
                      </PillButton>
                    </div>
                  </div>

                  <div className="workbench-preview" aria-hidden="true">
                    <div className="wp-row">
                      <IconFileText size={15} stroke={1.5} className="wp-icon" />
                      <div>
                        <div className="wp-label">Ticket Summary</div>
                        <div className="wp-text">
                          KYC passport verified; customer requesting personal loan disbursement window.
                        </div>
                      </div>
                    </div>
                    <div className="wp-row">
                      <IconMessageForward size={15} stroke={1.5} className="wp-icon" />
                      <div>
                        <div className="wp-label">Draft Reply &middot; Standard Tone</div>
                        <div className="wp-text">
                          Your ₹2,50,000 application CRB-2026-10428 is cleared for final review...
                        </div>
                      </div>
                    </div>
                    <div className="wp-row">
                      <IconChecklist size={15} stroke={1.5} className="wp-icon" />
                      <div>
                        <div className="wp-label">Next-Best Action &middot; High Priority</div>
                        <div className="wp-text">Inspect linked underwriting record &amp; send update</div>
                      </div>
                    </div>
                  </div>
                </div>
              </article>
            </div>
          </div>
        </section>
      </main>

      <footer className="landing-footer">
        <div className="landing-container landing-footer-inner">
          <div className="landing-footer-brand">
            <img src={crestlineMark} alt="Crestline" className="landing-brand-mark" />
            <span className="font-display">Crestline Banking</span>
          </div>

          <div className="landing-footer-links">
            <Link to="/products">Products</Link>
            <Link to="/login">Customer Login</Link>
            <Link to="/register">Create Account</Link>
            <Link to="/support-desk">Support Desk</Link>
          </div>

          <div className="api-health-pill tabular-nums" title="Live backend health status">
            <span className={`health-dot health-dot-${apiStatus}`} />
            <span>
              {apiStatus === 'ok'
                ? 'API Operational'
                : apiStatus === 'checking'
                  ? 'Checking API'
                  : 'API Offline'}
            </span>
          </div>
        </div>
      </footer>
    </div>
  )
}
