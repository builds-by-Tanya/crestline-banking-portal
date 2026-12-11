export const STAFF_ALLOWED_DOMAIN = 'crestlinebank.in'

export const BLOCKED_FREE_AND_DISPOSABLE_DOMAINS: readonly string[] = [
  'gmail.com',
  'googlemail.com',
  'yahoo.com',
  'yahoo.in',
  'yahoo.co.in',
  'outlook.com',
  'hotmail.com',
  'hotmail.co.in',
  'live.com',
  'live.in',
  'msn.com',
  'icloud.com',
  'me.com',
  'mac.com',
  'aol.com',
  'rediffmail.com',
  'proton.me',
  'protonmail.com',
  'zoho.com',
  'zohomail.in',
  'gmx.com',
  'yandex.com',
  'mail.com',
  'fastmail.com',
  'mailinator.com',
  'yopmail.com',
  'tempmail.com',
  '10minutemail.com',
  'guerrillamail.com',
  'sharklasers.com',
  'trashmail.com',
  'dispostable.com',
  'fakeinbox.com',
]

export const CUSTOMER_EMAIL_POLICY_ERROR =
  'Personal or disposable email addresses are not permitted. Please use your official work or organization email.'

export const STAFF_EMAIL_POLICY_ERROR =
  'Staff portal access requires an official @crestlinebank.in email address.'

function extractDomain(rawEmail: string): string | null {
  const trimmed = rawEmail.trim().toLowerCase()
  if (!trimmed || /\s/.test(trimmed)) return null

  const parts = trimmed.split('@')
  if (parts.length !== 2 || !parts[0] || !parts[1]) return null

  const domain = parts[1]
  if (domain.startsWith('.') || domain.endsWith('.') || domain.includes('..')) {
    return null
  }

  const labels = domain.split('.')
  if (labels.length < 2 || labels.some((label) => label.length === 0)) {
    return null
  }

  const tld = labels[labels.length - 1]
  if (!/^[a-z]{2,}$/.test(tld)) {
    return null
  }

  return domain
}

export function validateOfficialCustomerEmail(rawEmail: string): string | null {
  const domain = extractDomain(rawEmail)
  if (!domain) {
    return 'Enter a valid official email address.'
  }

  const isBlocked = BLOCKED_FREE_AND_DISPOSABLE_DOMAINS.some(
    (blocked) => domain === blocked || domain.endsWith(`.${blocked}`),
  )

  return isBlocked ? CUSTOMER_EMAIL_POLICY_ERROR : null
}

export function validateStaffEmail(rawEmail: string): string | null {
  const domain = extractDomain(rawEmail)
  if (!domain || domain !== STAFF_ALLOWED_DOMAIN) {
    return STAFF_EMAIL_POLICY_ERROR
  }
  return null
}
