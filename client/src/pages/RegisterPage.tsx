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
import { validateOfficialCustomerEmail } from '../lib/emailPolicy'
import { isValidIndianMobile, toNormalizedIndianMobile } from '../lib/formatters'
import { ApiError } from '../types/api'

export function RegisterPage() {
  const { isAuthenticated, register } = useAuth()
  const navigate = useNavigate()

  const [firstName, setFirstName] = useState('')
  const [lastName, setLastName] = useState('')
  const [email, setEmail] = useState('')
  const [emailTouched, setEmailTouched] = useState(false)
  const [phoneNumber, setPhoneNumber] = useState('')
  const [password, setPassword] = useState('')
  const [confirmPassword, setConfirmPassword] = useState('')
  const [error, setError] = useState('')
  const [fieldErrors, setFieldErrors] = useState<Record<string, string[]>>({})
  const [submitting, setSubmitting] = useState(false)

  if (isAuthenticated) {
    return <Navigate to="/applications" replace />
  }

  const clientEmailError =
    emailTouched || email.includes('@') ? validateOfficialCustomerEmail(email) : null

  const validate = (): string | null => {
    if (!firstName.trim() || !lastName.trim()) {
      return 'First name and last name are required.'
    }
    const emailErr = validateOfficialCustomerEmail(email)
    if (emailErr) {
      setEmailTouched(true)
      return emailErr
    }
    if (!isValidIndianMobile(phoneNumber)) {
      return 'Enter a valid 10-digit Indian mobile number starting with 6-9 (e.g., 98765 43210).'
    }
    if (
      password.length < 8 ||
      !/[a-z]/.test(password) ||
      !/[A-Z]/.test(password) ||
      !/\d/.test(password)
    ) {
      return 'Password must be at least 8 characters and include uppercase, lowercase, and a number.'
    }
    if (password !== confirmPassword) {
      return 'Passwords do not match.'
    }
    return null
  }

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault()
    setError('')
    setFieldErrors({})

    const clientError = validate()
    if (clientError) {
      setError(clientError)
      return
    }

    setSubmitting(true)
    try {
      await register({
        firstName: firstName.trim(),
        lastName: lastName.trim(),
        email: email.trim(),
        phoneNumber: toNormalizedIndianMobile(phoneNumber),
        password,
      })
      navigate('/profile', { replace: true })
    } catch (err) {
      if (err instanceof ApiError) {
        setError(err.detail)
        setFieldErrors(err.fieldErrors)
      } else {
        setError('Unable to create account. Please try again.')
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
            <span className="auth-showcase-eyebrow">NEW CUSTOMER ONBOARDING</span>
            <h2 className="auth-showcase-heading">
              Open your profile and apply across five retail banking products.
            </h2>
          </div>

          <div className="auth-showcase-card-wrap">
            <BankingCard
              name="Crestline Cashback"
              tierLabel="REWARDS CREDIT"
              maskedNumber="4532 •••• •••• 8814"
              rateLabel="18.99% APR"
              variant="cashback"
              className="auth-showcase-card"
            />
          </div>

          <ul className="auth-facts">
            <li className="auth-fact-item">
              <IconShieldLock size={16} stroke={1.5} className="auth-fact-icon" />
              <span>Password hashed with BCrypt and verified server-side</span>
            </li>
            <li className="auth-fact-item">
              <IconFileCheck size={16} stroke={1.5} className="auth-fact-icon" />
              <span>Upload Passport, National ID, or Address Proof after sign-up</span>
            </li>
            <li className="auth-fact-item">
              <IconTimeline size={16} stroke={1.5} className="auth-fact-icon" />
              <span>Track underwriting decisions and support cases in real time</span>
            </li>
          </ul>
        </div>

        <div className="meta-timestamp">Crestline Banking Portal</div>
      </aside>

      <main className="auth-form-pane">
        <div className="auth-card auth-card-wide">
          <div className="auth-brand">
            <img src={crestlineMark} alt="Crestline Banking" className="brand-mark" />
            <div>
              <h1 className="auth-title">Open a customer account</h1>
              <p className="auth-subtitle">Complete your credentials to begin profile onboarding</p>
            </div>
          </div>

          {error && (
            <div className="alert alert-error" role="alert">
              <IconAlertCircle size={16} stroke={1.5} />
              <span>{error}</span>
            </div>
          )}

          <form className="form-stack" onSubmit={handleSubmit} noValidate>
            <div className="form-row">
              <div className="field">
                <label htmlFor="reg-first-name">First name</label>
                <input
                  id="reg-first-name"
                  type="text"
                  autoComplete="given-name"
                  value={firstName}
                  onChange={(e) => setFirstName(e.target.value)}
                  required
                />
              </div>

              <div className="field">
                <label htmlFor="reg-last-name">Last name</label>
                <input
                  id="reg-last-name"
                  type="text"
                  autoComplete="family-name"
                  value={lastName}
                  onChange={(e) => setLastName(e.target.value)}
                  required
                />
              </div>
            </div>

            <div className="field">
              <label htmlFor="reg-email">Email Address</label>
              <input
                id="reg-email"
                type="email"
                autoComplete="email"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                onBlur={() => setEmailTouched(true)}
                placeholder="name@gmail.com or name@company.in"
                required
              />
              <span className="field-hint">
                Use a valid personal or official email address. Disposable or temporary emails are
                not accepted.
              </span>
              {(fieldErrors.Email?.[0] || clientEmailError) && (
                <span className="field-error">{fieldErrors.Email?.[0] ?? clientEmailError}</span>
              )}
            </div>

            <div className="field">
              <label htmlFor="reg-phone">Mobile number</label>
              <div className="input-prefix-wrap phone-prefix">
                <span className="input-prefix-symbol tabular-nums" aria-hidden="true">
                  +91
                </span>
                <input
                  id="reg-phone"
                  type="tel"
                  autoComplete="tel-national"
                  className="tabular-nums"
                  value={phoneNumber}
                  onChange={(e) => setPhoneNumber(e.target.value)}
                  placeholder="98765 43210"
                  required
                />
              </div>
              {fieldErrors.PhoneNumber?.[0] && (
                <span className="field-error">{fieldErrors.PhoneNumber[0]}</span>
              )}
            </div>

            <div className="form-row">
              <div className="field">
                <label htmlFor="reg-password">Password</label>
                <input
                  id="reg-password"
                  type="password"
                  autoComplete="new-password"
                  value={password}
                  onChange={(e) => setPassword(e.target.value)}
                  placeholder="Min 8 chars, mixed case + number"
                  required
                />
              </div>

              <div className="field">
                <label htmlFor="reg-confirm">Confirm password</label>
                <input
                  id="reg-confirm"
                  type="password"
                  autoComplete="new-password"
                  value={confirmPassword}
                  onChange={(e) => setConfirmPassword(e.target.value)}
                  required
                />
              </div>
            </div>

            <PillButton type="submit" variant="primary" fullWidth disabled={submitting}>
              {submitting ? 'Creating account...' : 'Create account'}
            </PillButton>
          </form>

          <div className="auth-footer">
            <span>Already registered?</span> <Link to="/login">Sign in</Link>
          </div>
        </div>
      </main>
    </div>
  )
}
