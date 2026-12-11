import { useState, type FormEvent } from 'react'
import { Link, Navigate, useNavigate } from 'react-router-dom'
import {
  IconAlertCircle,
  IconArrowLeft,
  IconFileCheck,
  IconShieldLock,
  IconTimeline,
} from '@tabler/icons-react'
import crestlineMark from '../assets/crestline-mark.svg'
import { BankingCard } from '../components/BankingCardFan'
import { PillButton } from '../components/PillButton'
import { useAuth } from '../context/AuthContext'
import { ApiError } from '../types/api'

export function LoginPage() {
  const { isAuthenticated, user, login } = useAuth()
  const navigate = useNavigate()

  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [submitting, setSubmitting] = useState(false)

  if (isAuthenticated && user) {
    const landing =
      user.role === 'SupportAgent' || user.role === 'Admin'
        ? '/support-desk'
        : '/applications'
    return <Navigate to={landing} replace />
  }

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault()
    setError('')

    const normalizedEmail = email.trim()
    if (!normalizedEmail || !normalizedEmail.includes('@')) {
      setError('Enter a valid email address.')
      return
    }
    if (!password) {
      setError('Enter your password.')
      return
    }

    setSubmitting(true)
    try {
      const signedIn = await login({ email: normalizedEmail, password })
      if (signedIn.role === 'SupportAgent' || signedIn.role === 'Admin') {
        navigate('/support-desk', { replace: true })
      } else {
        navigate('/applications', { replace: true })
      }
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
            <span className="auth-showcase-eyebrow">CRESTLINE DIGITAL BANKING</span>
            <h2 className="auth-showcase-heading">
              Direct account onboarding and real-time review clarity.
            </h2>
          </div>

          <div className="auth-showcase-card-wrap">
            <BankingCard
              name="Crestline Core"
              tierLabel="SAVINGS & CHECKING"
              maskedNumber="4532 •••• •••• 4109"
              rateLabel="4.15% APR"
              variant="core"
              className="auth-showcase-card"
            />
          </div>

          <ul className="auth-facts">
            <li className="auth-fact-item">
              <IconShieldLock size={16} stroke={1.5} className="auth-fact-icon" />
              <span>Encrypted JWT sessions with role-scoped API access</span>
            </li>
            <li className="auth-fact-item">
              <IconFileCheck size={16} stroke={1.5} className="auth-fact-icon" />
              <span>Private Amazon S3 KYC vault with pre-signed document links</span>
            </li>
            <li className="auth-fact-item">
              <IconTimeline size={16} stroke={1.5} className="auth-fact-icon" />
              <span>Full status audit trail and automated SES decision alerts</span>
            </li>
          </ul>
        </div>

        <div className="meta-timestamp">Crestline Banking Portal</div>
      </aside>

      <main className="auth-form-pane">
        <div className="auth-card">
          <div className="auth-brand">
            <img src={crestlineMark} alt="Crestline Banking" className="brand-mark" />
            <div>
              <h1 className="auth-title">Sign in to Crestline</h1>
              <p className="auth-subtitle">Retail customer portal and support workbench</p>
            </div>
          </div>

          {error && (
            <div className="alert alert-error" role="alert">
              <IconAlertCircle size={16} stroke={1.5} />
              <span>{error}</span>
            </div>
          )}

          <form className="form-stack" onSubmit={handleSubmit} noValidate>
            <div className="field">
              <label htmlFor="login-email">Email address</label>
              <input
                id="login-email"
                type="email"
                autoComplete="email"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                placeholder="rohan.verma@gmail.com or name@company.in"
                required
              />
            </div>

            <div className="field">
              <label htmlFor="login-password">Password</label>
              <input
                id="login-password"
                type="password"
                autoComplete="current-password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                placeholder="Enter password"
                required
              />
            </div>

            <PillButton type="submit" variant="primary" fullWidth disabled={submitting}>
              {submitting ? 'Signing in...' : 'Sign in'}
            </PillButton>
          </form>

          <div className="auth-footer">
            <div>
              <span>New to Crestline Banking?</span>{' '}
              <Link to="/register">Create a customer account</Link>
            </div>
            <div className="auth-footer-secondary">
              <span>Internal operator?</span>{' '}
              <Link to="/admin/login">Staff Portal</Link>
            </div>
          </div>
        </div>
      </main>
    </div>
  )
}
