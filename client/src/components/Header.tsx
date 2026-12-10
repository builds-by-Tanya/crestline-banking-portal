import { useCallback, useEffect, useRef, useState } from 'react'
import { Link, NavLink, useNavigate } from 'react-router-dom'
import {
  IconBell,
  IconBuildingBank,
  IconClipboardCheck,
  IconFileCheck,
  IconFileText,
  IconHeadset,
  IconLogout,
  IconUser,
} from '@tabler/icons-react'
import crestlineMark from '../assets/crestline-mark.svg'
import { useAuth } from '../context/AuthContext'
import { notificationsApi } from '../lib/api'
import type { NotificationItem } from '../types/api'

function formatRelativeTime(iso: string): string {
  const date = new Date(iso)
  if (Number.isNaN(date.getTime())) return iso
  return date.toLocaleString(undefined, {
    month: 'short',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
  })
}

export function Header() {
  const { user, logout } = useAuth()
  const navigate = useNavigate()

  const isCustomer = user?.role === 'Customer'
  const isSupportStaff = user?.role === 'SupportAgent' || user?.role === 'Admin'
  const displayName = user
    ? [user.firstName, user.lastName].filter(Boolean).join(' ') || user.email
    : ''

  const [dropdownOpen, setDropdownOpen] = useState(false)
  const [notifications, setNotifications] = useState<NotificationItem[]>([])
  const [unreadCount, setUnreadCount] = useState(0)
  const dropdownRef = useRef<HTMLDivElement | null>(null)

  const refreshNotifications = useCallback(async () => {
    if (!user) return
    try {
      const res = await notificationsApi.list()
      setNotifications(res.notifications.slice(0, 6))
      setUnreadCount(res.unreadCount)
    } catch {
      // Keep header resilient if notifications fail to fetch
    }
  }, [user])

  useEffect(() => {
    void refreshNotifications()
  }, [refreshNotifications])

  useEffect(() => {
    if (!dropdownOpen) return
    const handleOutside = (event: MouseEvent) => {
      if (dropdownRef.current && !dropdownRef.current.contains(event.target as Node)) {
        setDropdownOpen(false)
      }
    }
    document.addEventListener('mousedown', handleOutside)
    return () => document.removeEventListener('mousedown', handleOutside)
  }, [dropdownOpen])

  const handleToggleNotifications = () => {
    const next = !dropdownOpen
    setDropdownOpen(next)
    if (next) {
      void refreshNotifications()
    }
  }

  const handleNotificationClick = async (item: NotificationItem) => {
    setDropdownOpen(false)
    if (!item.isRead) {
      try {
        await notificationsApi.markRead(item.id)
        setUnreadCount((c) => Math.max(0, c - 1))
        setNotifications((prev) =>
          prev.map((n) => (n.id === item.id ? { ...n, isRead: true } : n)),
        )
      } catch {
        // Ignore read-marking failures during navigation
      }
    }

    if (item.productApplicationId) {
      navigate(
        isSupportStaff
          ? `/review/${item.productApplicationId}`
          : `/applications/${item.productApplicationId}`,
      )
    } else {
      navigate('/kyc')
    }
  }

  const handleMarkAllRead = async () => {
    try {
      await notificationsApi.markAllRead()
      setUnreadCount(0)
      setNotifications((prev) => prev.map((n) => ({ ...n, isRead: true })))
    } catch {
      // Ignore transient errors
    }
  }

  const handleSignOut = () => {
    logout()
    navigate('/login', { replace: true })
  }

  return (
    <header className="top-header">
      <div className="header-left">
        <NavLink to={isSupportStaff ? '/review' : '/products'} className="brand">
          <img src={crestlineMark} alt="Crestline Banking" className="brand-mark" />
          <span>Crestline Banking</span>
        </NavLink>

        {user && (
          <nav className="header-nav" aria-label="Primary navigation">
            {isCustomer && (
              <>
                <NavLink
                  to="/products"
                  className={({ isActive }) => `nav-item ${isActive ? 'active' : ''}`}
                >
                  <IconBuildingBank size={16} stroke={1.5} />
                  <span>Products</span>
                </NavLink>

                <NavLink
                  to="/applications"
                  className={({ isActive }) => `nav-item ${isActive ? 'active' : ''}`}
                >
                  <IconFileText size={16} stroke={1.5} />
                  <span>Applications</span>
                </NavLink>

                <NavLink
                  to="/kyc"
                  className={({ isActive }) => `nav-item ${isActive ? 'active' : ''}`}
                >
                  <IconFileCheck size={16} stroke={1.5} />
                  <span>KYC Documents</span>
                </NavLink>

                <NavLink
                  to="/support"
                  className={({ isActive }) => `nav-item ${isActive ? 'active' : ''}`}
                >
                  <IconHeadset size={16} stroke={1.5} />
                  <span>Support</span>
                </NavLink>
              </>
            )}

            {isSupportStaff && (
              <>
                <NavLink
                  to="/review"
                  className={({ isActive }) => `nav-item ${isActive ? 'active' : ''}`}
                >
                  <IconClipboardCheck size={16} stroke={1.5} />
                  <span>Review Queue</span>
                </NavLink>

                <NavLink
                  to="/support-desk"
                  className={({ isActive }) => `nav-item ${isActive ? 'active' : ''}`}
                >
                  <IconHeadset size={16} stroke={1.5} />
                  <span>Support Desk</span>
                </NavLink>
              </>
            )}

            <NavLink
              to="/profile"
              className={({ isActive }) => `nav-item ${isActive ? 'active' : ''}`}
            >
              <IconUser size={16} stroke={1.5} />
              <span>Profile</span>
            </NavLink>
          </nav>
        )}
      </div>

      {user && (
        <div className="header-right">
          <div className="notif-wrapper" ref={dropdownRef}>
            <button
              type="button"
              className="notif-button"
              onClick={handleToggleNotifications}
              aria-label="Notifications"
              aria-expanded={dropdownOpen}
            >
              <IconBell size={18} stroke={1.5} />
              {unreadCount > 0 && (
                <span className="notif-badge tabular-nums">{unreadCount}</span>
              )}
            </button>

            {dropdownOpen && (
              <div className="notif-dropdown" role="menu">
                <div className="notif-dropdown-header">
                  <span>Notifications</span>
                  <div className="notif-dropdown-actions">
                    {unreadCount > 0 && (
                      <button
                        type="button"
                        className="text-link-button"
                        onClick={() => void handleMarkAllRead()}
                      >
                        Mark all read
                      </button>
                    )}
                    <Link
                      to="/notifications"
                      className="inline-link"
                      onClick={() => setDropdownOpen(false)}
                    >
                      View all
                    </Link>
                  </div>
                </div>

                {notifications.length === 0 ? (
                  <div className="notif-empty">No notifications yet.</div>
                ) : (
                  <div className="notif-dropdown-list">
                    {notifications.map((item) => (
                      <button
                        key={item.id}
                        type="button"
                        className={`notif-dropdown-item ${item.isRead ? '' : 'unread'}`}
                        onClick={() => void handleNotificationClick(item)}
                      >
                        <div className="notif-item-title">{item.title}</div>
                        <div className="notif-item-msg">{item.message}</div>
                        <div className="notif-item-time tabular-nums">
                          {formatRelativeTime(item.createdAt)}
                        </div>
                      </button>
                    ))}
                  </div>
                )}
              </div>
            )}
          </div>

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
