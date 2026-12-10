import { useState, type FormEvent } from 'react'
import { Link, Navigate, useNavigate } from 'react-router-dom'
import { IconAlertCircle, IconUserPlus } from '@tabler/icons-react'
import crestlineMark from '../assets/crestline-mark.svg'
import { useAuth } from '../context/AuthContext'
import { ApiError } from '../types/api'

export function RegisterPage() {
  const { isAuthenticated, register } = useAuth()
  const navigate = useNavigate()

  const [firstName, setFirstName] = useState('')
  const [lastName, setLastName] = useState('')
  const [email, setEmail] = useState('')
  const [phoneNumber, setPhoneNumber] = useState('')
  const [password, setPassword] = useState('')
  const [confirmPassword, setConfirmPassword] = useState('')
  const [error, setError] = useState('')
  const [fieldErrors, setFieldErrors] = useState<Record<string, string[]>>({})
  const [submitting, setSubmitting] = useState(false)

  if (isAuthenticated) {
    return <Navigate to="/applications" replace />
  }

  const validate = (): string | null => {
    if (!firstName.trim() || !lastName.trim()) {
      return 'First name and last name are required.'
    }
    if (!email.trim() || !email.includes('@')) {
      return 'Enter a valid email address.'
    }
    if (!phoneNumber.trim() || phoneNumber.replace(/\D/g, '').length < 10) {
      return 'Enter a valid phone number (at least 10 digits).'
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
        phoneNumber: phoneNumber.trim(),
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
    <div className="auth-shell">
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
            <label htmlFor="reg-email">Email address</label>
            <input
              id="reg-email"
              type="email"
              autoComplete="email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              placeholder="name@example.com"
              required
            />
            {fieldErrors.Email?.[0] && (
              <span className="field-error">{fieldErrors.Email[0]}</span>
            )}
          </div>

          <div className="field">
            <label htmlFor="reg-phone">Phone number</label>
            <input
              id="reg-phone"
              type="tel"
              autoComplete="tel"
              className="tabular-nums"
              value={phoneNumber}
              onChange={(e) => setPhoneNumber(e.target.value)}
              placeholder="+1 (555) 234-5678"
              required
            />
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

          <button type="submit" className="primary-button full-width" disabled={submitting}>
            <IconUserPlus size={15} stroke={1.5} />
            <span>{submitting ? 'Creating account...' : 'Create account'}</span>
          </button>
        </form>

        <div className="auth-footer">
          <span>Already registered?</span> <Link to="/login">Sign in</Link>
        </div>
      </div>
    </div>
  )
}
