import { NavLink, useNavigate } from 'react-router-dom'
import {
  IconFileText,
  IconHeadset,
  IconLogout,
  IconUser,
} from '@tabler/icons-react'
import crestlineMark from '../assets/crestline-mark.svg'
import { useAuth } from '../context/AuthContext'

export function Header() {
  const { user, logout } = useAuth()
  const navigate = useNavigate()

  const isSupportStaff = user?.role === 'SupportAgent' || user?.role === 'Admin'
  const displayName = user
    ? [user.firstName, user.lastName].filter(Boolean).join(' ') || user.email
    : ''

  const handleSignOut = () => {
    logout()
    navigate('/login', { replace: true })
  }

  return (
    <header className="top-header">
      <div className="header-left">
        <NavLink to="/profile" className="brand">
          <img src={crestlineMark} alt="Crestline Banking" className="brand-mark" />
          <span>Crestline Banking</span>
        </NavLink>

        {user && (
          <nav className="header-nav" aria-label="Primary navigation">
            <NavLink
              to="/profile"
              className={({ isActive }) => `nav-item ${isActive ? 'active' : ''}`}
            >
              <IconUser size={16} stroke={1.5} />
              <span>Profile</span>
            </NavLink>

            <span
              className="nav-item disabled"
              title="Available in Day 2 milestone"
              aria-disabled="true"
            >
              <IconFileText size={16} stroke={1.5} />
              <span>Applications</span>
            </span>

            {isSupportStaff && (
              <NavLink
                to="/support"
                className={({ isActive }) => `nav-item ${isActive ? 'active' : ''}`}
              >
                <IconHeadset size={16} stroke={1.5} />
                <span>Support Desk</span>
              </NavLink>
            )}
          </nav>
        )}
      </div>

      {user && (
        <div className="header-right">
          <div className="user-pill">
            <span className="user-name">{displayName}</span>
            <span className="user-role">{user.role}</span>
          </div>
          <button type="button" className="secondary-button" onClick={handleSignOut}>
            <IconLogout size={15} stroke={1.5} />
            <span>Sign out</span>
          </button>
        </div>
      )}
    </header>
  )
}
