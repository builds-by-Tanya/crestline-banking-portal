import { useState, type FormEvent } from 'react'
import { Link, Navigate, useNavigate } from 'react-router-dom'
import {
  IconAlertCircle,
  IconArrowLeft,
  IconClipboardCheck,
  IconHeadset,
  IconShieldLock,
} from '@tabler/icons-react'
import crestlineMark from '../assets/crestline-mark.svg'
import { BankingCard } from '../components/BankingCardFan'
import { PillButton } from '../components/PillButton'
import { useAuth } from '../context/AuthContext'
import { validateStaffEmail } from '../lib/emailPolicy'
import { ApiError } from '../types/api'

export function AdminLoginPage() {
  const { isAuthenticated, user, login, logout } = useAuth()
  const navigate = useNavigate()

  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [emailError, setEmailError] = useState('')
  const [error, setError] = useState('')
  const [customerBlocked, setCustomerBlocked] = useState(false)
  const [submitting, setSubmitting] = useState(false)

  if (isAuthenticated && user) {
    if (user.role === 'Admin') {
      return <Navigate to="/review" replace />
    }
    if (user.role === 'SupportAgent') {
      return <Navigate to="/support-desk" replace />
    }
  }

  const handleEmailChange = (value: string) => {
    setEmail(value)
    if (value.includes('@')) {
      setEmailError(validateStaffEmail(value) ?? '')
    } else {
      setEmailError('')
    }
  }

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault()
    setError('')
    setEmailError('')
    setCustomerBlocked(false)

    const normalizedEmail = email.trim()
    const staffEmailErr = validateStaffEmail(normalizedEmail)
    if (staffEmailErr) {
      setEmailError(staffEmailErr)
      setError(staffEmailErr)
      return
    }
    if (!password) {
      setError('Enter your password.')
      return
    }

    setSubmitting(true)
    try {
      const signedIn = await login({
        email: normalizedEmail,
        password,
        requireStaffDomain: true,
      })
      if (signedIn.role === 'Admin') {
        navigate('/review', { replace: true })
        return
      }
      if (signedIn.role === 'SupportAgent') {
        navigate('/support-desk', { replace: true })
        return
      }

      logout()
      setCustomerBlocked(true)
      setError(
        'This portal is restricted to internal staff. Please sign in through the Customer Portal.',
      )
    } catch (err) {
      if (err instanceof ApiError) {
        setError(err.detail)
      } else {
        setError('Unable to sign in. Please try again.')
      }
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <div className="auth-split-shell">
      <aside className="auth-showcase">
        <div className="section-header-inline">
          <Link to="/" className="brand">
            <img src={crestlineMark} alt="Crestline" className="brand-mark" />
            <span>Crestline</span>
          </Link>
          <Link to="/" className="secondary-button link-button">
            <IconArrowLeft size={14} stroke={1.5} />
            <span>Overview</span>
          </Link>
        </div>

        <div className="auth-showcase-body">
          <div>
            <span className="auth-showcase-eyebrow">INTERNAL ACCESS — ADMIN &amp; SUPPORT DESK</span>
            <h2 className="auth-showcase-heading">
              Underwriting decisions, KYC audit, and customer ticket resolution.
            </h2>
          </div>

          <div className="auth-showcase-card-wrap">
            <BankingCard
              name="Crestline Operations"
              tierLabel="INTERNAL WORKBENCH"
              maskedNumber="STAFF •••• PORTAL"
              rateLabel="ADMIN / AGENT"
              variant="private"
              className="auth-showcase-card"
            />
          </div>

          <ul className="auth-facts">
            <li className="auth-fact-item">
              <IconClipboardCheck size={16} stroke={1.5} className="auth-fact-icon" />
              <span>Verify KYC documents and approve or decline INR applications</span>
            </li>
            <li className="auth-fact-item">
              <IconHeadset size={16} stroke={1.5} className="auth-fact-icon" />
              <span>Triage support tickets with Bedrock summaries and Comprehend sentiment</span>
            </li>
            <li className="auth-fact-item">
              <IconShieldLock size={16} stroke={1.5} className="auth-fact-icon" />
              <span>Role-scoped access restricted to Admin and SupportAgent accounts</span>
            </li>
          </ul>
        </div>

        <div className="meta-timestamp">Crestline Banking Operations</div>
      </aside>

      <main className="auth-form-pane">
        <div className="auth-card">
          <div style={{ marginBottom: 14 }}>
            <span className="staff-access-badge">Internal Access — Admin &amp; Support Desk</span>
          </div>

          <div className="auth-brand">
            <img src={crestlineMark} alt="Crestline Banking" className="brand-mark" />
            <div>
              <h1 className="auth-title">Staff &amp; Underwriting Portal</h1>
              <p className="auth-subtitle">Sign in with your internal Crestline operator account</p>
            </div>
          </div>

          {isAuthenticated && user?.role === 'Customer' && !error && (
            <div className="alert alert-info" role="status">
              <IconAlertCircle size={16} stroke={1.5} />
              <div>
                <span>
                  You are currently signed in as a Customer. Sign in with an Admin or SupportAgent
                  account below, or{' '}
                  <Link to="/applications" className="inline-link">
                    return to your dashboard
                  </Link>
                  .
                </span>
              </div>
            </div>
          )}

          {error && (
            <div className="alert alert-error" role="alert">
              <IconAlertCircle size={16} stroke={1.5} />
              <div>
                <span>{error}</span>
                {customerBlocked && (
                  <div style={{ marginTop: 6 }}>
                    <Link to="/login" className="inline-link">
                      Go to Customer Login
                    </Link>
                  </div>
                )}
              </div>
            </div>
          )}

          <form className="form-stack" onSubmit={handleSubmit} noValidate>
            <div className="field">
              <label htmlFor="staff-login-email">Official Staff Email</label>
              <input
                id="staff-login-email"
                type="email"
                autoComplete="email"
                value={email}
                onChange={(e) => handleEmailChange(e.target.value)}
                placeholder="name@crestlinebank.in"
                required
              />
              {emailError && <span className="field-error">{emailError}</span>}
            </div>

            <div className="field">
              <label htmlFor="staff-login-password">Password</label>
              <input
                id="staff-login-password"
                type="password"
                autoComplete="current-password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                placeholder="Enter password"
                required
              />
            </div>

            <PillButton type="submit" variant="primary" fullWidth disabled={submitting}>
              {submitting ? 'Verifying staff access...' : 'Sign in to Staff Portal'}
            </PillButton>
          </form>

          <div className="auth-footer">
            <span>Looking for retail banking?</span>{' '}
            <Link to="/login">Customer Login</Link>
          </div>
        </div>
      </main>
    </div>
  )
}
