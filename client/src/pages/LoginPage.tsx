import { useState, type FormEvent } from 'react'
import { Link, Navigate, useNavigate } from 'react-router-dom'
import { IconAlertCircle, IconLock } from '@tabler/icons-react'
import crestlineMark from '../assets/crestline-mark.svg'
import { useAuth } from '../context/AuthContext'
import { ApiError } from '../types/api'

export function LoginPage() {
  const { isAuthenticated, login } = useAuth()
  const navigate = useNavigate()

  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [submitting, setSubmitting] = useState(false)

  if (isAuthenticated) {
    return <Navigate to="/profile" replace />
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
      const user = await login({ email: normalizedEmail, password })
      if (user.role === 'SupportAgent' || user.role === 'Admin') {
        navigate('/support', { replace: true })
      } else {
        navigate('/profile', { replace: true })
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
    <div className="auth-shell">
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
              placeholder="name@example.com"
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

          <button type="submit" className="primary-button full-width" disabled={submitting}>
            <IconLock size={15} stroke={1.5} />
            <span>{submitting ? 'Signing in...' : 'Sign in'}</span>
          </button>
        </form>

        <div className="auth-footer">
          <span>New to Crestline Banking?</span>{' '}
          <Link to="/register">Create a customer account</Link>
        </div>
      </div>
    </div>
  )
}
