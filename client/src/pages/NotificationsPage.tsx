import { useCallback, useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import {
  IconAlertCircle,
  IconBell,
  IconCheck,
  IconMail,
} from '@tabler/icons-react'
import { Header } from '../components/Header'
import { useAuth } from '../context/AuthContext'
import { notificationsApi } from '../lib/api'
import {
  ApiError,
  type EmailDeliveryStatus,
  type NotificationItem,
} from '../types/api'

const EMAIL_BADGE_LABELS: Record<EmailDeliveryStatus, string | null> = {
  NotAttempted: null,
  Sent: 'Email Sent',
  SimulatedLocal: 'Email Logged (Local)',
  Failed: 'Email Failed',
}

function formatDateTime(iso: string): string {
  const date = new Date(iso)
  if (Number.isNaN(date.getTime())) return iso
  return date.toLocaleString(undefined, {
    year: 'numeric',
    month: 'short',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
  })
}

export function NotificationsPage() {
  const { user } = useAuth()
  const navigate = useNavigate()
  const isSupportStaff = user?.role === 'SupportAgent' || user?.role === 'Admin'

  const [notifications, setNotifications] = useState<NotificationItem[]>([])
  const [unreadCount, setUnreadCount] = useState(0)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [markingAll, setMarkingAll] = useState(false)

  const loadNotifications = useCallback(async () => {
    const res = await notificationsApi.list()
    setNotifications(res.notifications)
    setUnreadCount(res.unreadCount)
  }, [])

  useEffect(() => {
    let cancelled = false
    setLoading(true)
    loadNotifications()
      .catch((err) => {
        if (!cancelled) {
          setError(err instanceof ApiError ? err.detail : 'Unable to load notifications.')
        }
      })
      .finally(() => {
        if (!cancelled) setLoading(false)
      })
    return () => {
      cancelled = true
    }
  }, [loadNotifications])

  const handleMarkAllRead = async () => {
    setMarkingAll(true)
    try {
      await notificationsApi.markAllRead()
      setUnreadCount(0)
      setNotifications((prev) =>
        prev.map((n) => ({ ...n, isRead: true, readAt: n.readAt ?? new Date().toISOString() })),
      )
    } catch (err) {
      setError(err instanceof ApiError ? err.detail : 'Unable to mark notifications read.')
    } finally {
      setMarkingAll(false)
    }
  }

  const handleOpen = async (item: NotificationItem) => {
    if (!item.isRead) {
      try {
        const updated = await notificationsApi.markRead(item.id)
        setNotifications((prev) => prev.map((n) => (n.id === item.id ? updated : n)))
        setUnreadCount((c) => Math.max(0, c - 1))
      } catch {
        // Proceed with navigation even if read marker fails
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

  return (
    <div className="app-shell">
      <Header />

      <main className="main-container">
        <div className="page-header">
          <div>
            <h1 className="page-title">Notifications</h1>
            <p className="page-subtitle">
              Application status updates, KYC review alerts, and decision notices.
            </p>
          </div>

          {unreadCount > 0 && (
            <button
              type="button"
              className="secondary-button"
              disabled={markingAll}
              onClick={() => void handleMarkAllRead()}
            >
              <IconCheck size={15} stroke={1.5} />
              <span>{markingAll ? 'Updating...' : `Mark all read (${unreadCount})`}</span>
            </button>
          )}
        </div>

        {loading && (
          <div className="surface-card">
            <span className="muted-text">Loading notifications...</span>
          </div>
        )}

        {error && (
          <div className="alert alert-error" role="alert">
            <IconAlertCircle size={16} stroke={1.5} />
            <span>{error}</span>
          </div>
        )}

        {!loading && !error && notifications.length === 0 && (
          <div className="surface-card empty-state">
            <IconBell size={24} stroke={1.5} className="muted-text" />
            <p className="muted-text" style={{ margin: '8px 0 0 0' }}>
              No notifications recorded yet.
            </p>
          </div>
        )}

        {!loading && !error && notifications.length > 0 && (
          <div className="notif-list">
            {notifications.map((item) => {
              const deliveryLabel = EMAIL_BADGE_LABELS[item.emailDeliveryStatus]
              return (
                <button
                  key={item.id}
                  type="button"
                  className={`surface-card notif-row ${item.isRead ? 'read' : 'unread'}`}
                  onClick={() => void handleOpen(item)}
                >
                  <div className="notif-row-main">
                    <div className="notif-row-title-line">
                      {!item.isRead && <span className="unread-dot" aria-label="Unread" />}
                      <span className="notif-row-title">{item.title}</span>
                      {deliveryLabel && (
                        <span className="delivery-tag">
                          <IconMail size={12} stroke={1.5} />
                          <span>{deliveryLabel}</span>
                        </span>
                      )}
                    </div>
                    <p className="notif-row-message">{item.message}</p>
                  </div>

                  <div className="notif-row-meta tabular-nums">
                    {formatDateTime(item.createdAt)}
                  </div>
                </button>
              )
            })}
          </div>
        )}
      </main>
    </div>
  )
}
