import { formatINR } from './currency'

export { formatINR }

const enInNumber = new Intl.NumberFormat('en-IN')

const enInDate = new Intl.DateTimeFormat('en-IN', {
  day: '2-digit',
  month: 'short',
  year: 'numeric',
})

const enInDateTime = new Intl.DateTimeFormat('en-IN', {
  day: '2-digit',
  month: 'short',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
})

const enInShortDateTime = new Intl.DateTimeFormat('en-IN', {
  day: '2-digit',
  month: 'short',
  hour: '2-digit',
  minute: '2-digit',
})

export function formatIndianNumber(value: number | null | undefined): string {
  if (value === null || value === undefined || Number.isNaN(value)) return '—'
  return enInNumber.format(value)
}

export function extractIndianMobileDigits(value: string | null | undefined): string {
  if (!value) return ''
  const compact = value.trim().replace(/[\s-]/g, '')
  const match = /^(?:\+?91)?([6-9]\d{9})$/.exec(compact)
  if (match) return match[1]
  return compact.replace(/^\+?91/, '')
}

export function isValidIndianMobile(value: string | null | undefined): boolean {
  if (!value) return false
  const compact = value.trim().replace(/[\s-]/g, '')
  return /^(?:\+?91)?[6-9]\d{9}$/.test(compact)
}

export function toNormalizedIndianMobile(value: string): string {
  const compact = value.trim().replace(/[\s-]/g, '')
  const match = /^(?:\+?91)?([6-9]\d{9})$/.exec(compact)
  return match ? `+91${match[1]}` : value.trim()
}

export function formatIndianPhone(value: string | null | undefined): string {
  if (!value || !value.trim()) return 'Not provided'
  const compact = value.trim().replace(/[\s-]/g, '')
  const match = /^(?:\+?91)?([6-9]\d{9})$/.exec(compact)
  if (!match) return value
  const digits = match[1]
  return `+91 ${digits.slice(0, 5)} ${digits.slice(5)}`
}

export function formatIndianPhoneInputValue(value: string | null | undefined): string {
  const digits = extractIndianMobileDigits(value)
  if (/^[6-9]\d{9}$/.test(digits)) {
    return `${digits.slice(0, 5)} ${digits.slice(5)}`
  }
  return digits
}

export function isValidIndianPinCode(value: string | null | undefined): boolean {
  if (!value) return false
  return /^[1-9]\d{5}$/.test(value.trim())
}

export function formatIndianDate(iso: string | null | undefined): string {
  if (!iso) return 'Not provided'
  const date = new Date(iso)
  if (Number.isNaN(date.getTime())) return iso
  return enInDate.format(date)
}

export function formatIndianDateTime(iso: string | null | undefined): string {
  if (!iso) return '—'
  const date = new Date(iso)
  if (Number.isNaN(date.getTime())) return iso
  return enInDateTime.format(date)
}

export function formatIndianShortDateTime(iso: string | null | undefined): string {
  if (!iso) return '—'
  const date = new Date(iso)
  if (Number.isNaN(date.getTime())) return iso
  return enInShortDateTime.format(date)
}
