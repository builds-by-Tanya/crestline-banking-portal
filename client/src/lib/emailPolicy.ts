export const STAFF_ALLOWED_DOMAIN = 'crestlinebank.in'

export const BLOCKED_DISPOSABLE_AND_FAKE_DOMAINS: readonly string[] = [
  'example.com',
  'example.org',
  'example.net',
  'test.com',
  'test.in',
  'fake.com',
  'invalid.com',
  'localhost',
  'domain.com',
  'mailinator.com',
  'yopmail.com',
  'tempmail.com',
  'temp-mail.org',
  '10minutemail.com',
  'guerrillamail.com',
  'guerrillamailblock.com',
  'sharklasers.com',
  'trashmail.com',
  'dispostable.com',
  'fakeinbox.com',
  'getnada.com',
  'throwawaymail.com',
  'mohmal.com',
]

export const CUSTOMER_EMAIL_POLICY_ERROR =
  'Disposable, temporary, or placeholder email addresses are not allowed. Please use a valid personal or official email.'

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
    return 'Enter a valid personal or official email address.'
  }

  const isBlocked = BLOCKED_DISPOSABLE_AND_FAKE_DOMAINS.some(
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
