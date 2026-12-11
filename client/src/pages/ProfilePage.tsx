import { useEffect, useState, type FormEvent } from 'react'
import {
  IconAlertCircle,
  IconCheck,
  IconDeviceFloppy,
  IconShieldCheck,
} from '@tabler/icons-react'
import { Header } from '../components/Header'
import { profileApi } from '../lib/api'
import {
  formatIndianDateTime,
  formatIndianPhone,
  formatIndianPhoneInputValue,
  isValidIndianMobile,
  isValidIndianPinCode,
  toNormalizedIndianMobile,
} from '../lib/formatters'
import { ApiError, type CustomerProfile, type KycStatus } from '../types/api'

const EMPLOYMENT_OPTIONS = [
  'Employed Full-Time',
  'Employed Part-Time',
  'Self-Employed',
  'Student',
  'Retired',
  'Unemployed',
]

const KYC_LABELS: Record<KycStatus, string> = {
  NotSubmitted: 'Not Submitted',
  Pending: 'Pending Review',
  Verified: 'Verified',
  Rejected: 'Rejected',
}

function formatTimestamp(iso: string): string {
  return formatIndianDateTime(iso)
}

export function ProfilePage() {
  const [profile, setProfile] = useState<CustomerProfile | null>(null)
  const [loading, setLoading] = useState(true)
  const [loadError, setLoadError] = useState('')

  const [firstName, setFirstName] = useState('')
  const [lastName, setLastName] = useState('')
  const [phoneNumber, setPhoneNumber] = useState('')
  const [dateOfBirth, setDateOfBirth] = useState('')
  const [addressLine1, setAddressLine1] = useState('')
  const [city, setCity] = useState('')
  const [stateCode, setStateCode] = useState('')
  const [postalCode, setPostalCode] = useState('')
  const [employmentStatus, setEmploymentStatus] = useState(EMPLOYMENT_OPTIONS[0])
  const [annualIncome, setAnnualIncome] = useState('0')

  const [saving, setSaving] = useState(false)
  const [saveError, setSaveError] = useState('')
  const [fieldErrors, setFieldErrors] = useState<Record<string, string[]>>({})
  const [savedMessage, setSavedMessage] = useState('')

  useEffect(() => {
    let cancelled = false
    profileApi
      .get()
      .then((data) => {
        if (cancelled) return
        setProfile(data)
        setFirstName(data.firstName)
        setLastName(data.lastName)
        setPhoneNumber(formatIndianPhoneInputValue(data.phoneNumber))
        setDateOfBirth(data.dateOfBirth ?? '')
        setAddressLine1(data.addressLine1)
        setCity(data.city)
        setStateCode(data.state)
        setPostalCode(data.postalCode)
        setEmploymentStatus(data.employmentStatus || EMPLOYMENT_OPTIONS[0])
        setAnnualIncome(String(data.annualIncome ?? 0))
      })
      .catch((err) => {
        if (cancelled) return
        setLoadError(
          err instanceof ApiError ? err.detail : 'Failed to load customer profile.',
        )
      })
      .finally(() => {
        if (!cancelled) setLoading(false)
      })

    return () => {
      cancelled = true
    }
  }, [])

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault()
    setSaveError('')
    setSavedMessage('')
    setFieldErrors({})

    if (!isValidIndianMobile(phoneNumber)) {
      setSaveError('Enter a valid 10-digit Indian mobile number (e.g., 98765 43210).')
      return
    }

    if (!dateOfBirth) {
      setSaveError('Date of birth is required.')
      return
    }

    if (!isValidIndianPinCode(postalCode)) {
      setSaveError('Enter a valid 6-digit Indian PIN code (e.g., 110001).')
      return
    }

    const parsedIncome = Number(annualIncome)
    if (Number.isNaN(parsedIncome) || parsedIncome < 0) {
      setSaveError('Annual income must be zero or greater.')
      return
    }

    setSaving(true)
    try {
      const updated = await profileApi.update({
        firstName: firstName.trim(),
        lastName: lastName.trim(),
        phoneNumber: toNormalizedIndianMobile(phoneNumber),
        dateOfBirth,
        addressLine1: addressLine1.trim(),
        city: city.trim(),
        state: stateCode.trim(),
        postalCode: postalCode.trim(),
        employmentStatus,
        annualIncome: parsedIncome,
      })
      setProfile(updated)
      setPhoneNumber(formatIndianPhoneInputValue(updated.phoneNumber))
      setSavedMessage(
        `Customer profile saved (${formatIndianPhone(updated.phoneNumber)}).`,
      )
    } catch (err) {
      if (err instanceof ApiError) {
        setSaveError(err.detail)
        setFieldErrors(err.fieldErrors)
      } else {
        setSaveError('Unable to save profile changes.')
      }
    } finally {
      setSaving(false)
    }
  }

  const kycStatus: KycStatus = profile?.kycStatus ?? 'NotSubmitted'
  const kycClass =
    kycStatus === 'Verified'
      ? 'kyc-badge verified'
      : kycStatus === 'Rejected'
        ? 'kyc-badge rejected'
        : kycStatus === 'Pending'
          ? 'kyc-badge pending'
          : 'kyc-badge muted'

  return (
    <div className="app-shell">
      <Header />

      <main className="main-container">
        <div className="page-header">
          <div>
            <h1 className="page-title">Customer Profile</h1>
            <p className="page-subtitle">
              Maintain verified identity, residential address, and income details.
            </p>
          </div>

          {profile && (
            <div className="profile-meta">
              <span className={kycClass}>
                <IconShieldCheck size={14} stroke={1.5} />
                <span>KYC: {KYC_LABELS[kycStatus]}</span>
              </span>
              <span className="meta-timestamp tabular-nums">
                Last updated {formatTimestamp(profile.updatedAt)}
              </span>
            </div>
          )}
        </div>

        {loading && (
          <div className="surface-card">
            <span className="muted-text">Loading profile...</span>
          </div>
        )}

        {loadError && (
          <div className="alert alert-error" role="alert">
            <IconAlertCircle size={16} stroke={1.5} />
            <span>{loadError}</span>
          </div>
        )}

        {!loading && !loadError && profile && (
          <form className="form-stack" onSubmit={handleSubmit} noValidate>
            {saveError && (
              <div className="alert alert-error" role="alert">
                <IconAlertCircle size={16} stroke={1.5} />
                <span>{saveError}</span>
              </div>
            )}

            {savedMessage && (
              <div className="alert alert-success" role="status">
                <IconCheck size={16} stroke={1.5} />
                <span>{savedMessage}</span>
              </div>
            )}

            <section className="surface-card">
              <h2 className="card-title">Personal Details</h2>

              <div className="form-grid-2">
                <div className="field">
                  <label htmlFor="prof-first-name">First name</label>
                  <input
                    id="prof-first-name"
                    type="text"
                    value={firstName}
                    onChange={(e) => setFirstName(e.target.value)}
                    required
                  />
                  {fieldErrors.FirstName?.[0] && (
                    <span className="field-error">{fieldErrors.FirstName[0]}</span>
                  )}
                </div>

                <div className="field">
                  <label htmlFor="prof-last-name">Last name</label>
                  <input
                    id="prof-last-name"
                    type="text"
                    value={lastName}
                    onChange={(e) => setLastName(e.target.value)}
                    required
                  />
                  {fieldErrors.LastName?.[0] && (
                    <span className="field-error">{fieldErrors.LastName[0]}</span>
                  )}
                </div>

                <div className="field">
                  <label htmlFor="prof-email">Email address</label>
                  <input id="prof-email" type="email" value={profile.email} disabled />
                </div>

                <div className="field">
                  <label htmlFor="prof-phone">Mobile number</label>
                  <div className="input-prefix-wrap phone-prefix">
                    <span className="input-prefix-symbol tabular-nums" aria-hidden="true">
                      +91
                    </span>
                    <input
                      id="prof-phone"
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

                <div className="field">
                  <label htmlFor="prof-dob">Date of birth</label>
                  <input
                    id="prof-dob"
                    type="date"
                    className="tabular-nums"
                    value={dateOfBirth}
                    onChange={(e) => setDateOfBirth(e.target.value)}
                    required
                  />
                  {fieldErrors.DateOfBirth?.[0] && (
                    <span className="field-error">{fieldErrors.DateOfBirth[0]}</span>
                  )}
                </div>
              </div>
            </section>

            <section className="surface-card">
              <h2 className="card-title">Address &amp; Employment</h2>

              <div className="form-grid-2">
                <div className="field field-span-2">
                  <label htmlFor="prof-address">Street address</label>
                  <input
                    id="prof-address"
                    type="text"
                    value={addressLine1}
                    onChange={(e) => setAddressLine1(e.target.value)}
                    placeholder="14 Connaught Place, Block B"
                    required
                  />
                  {fieldErrors.AddressLine1?.[0] && (
                    <span className="field-error">{fieldErrors.AddressLine1[0]}</span>
                  )}
                </div>

                <div className="field">
                  <label htmlFor="prof-city">City</label>
                  <input
                    id="prof-city"
                    type="text"
                    value={city}
                    onChange={(e) => setCity(e.target.value)}
                    placeholder="New Delhi"
                    required
                  />
                  {fieldErrors.City?.[0] && (
                    <span className="field-error">{fieldErrors.City[0]}</span>
                  )}
                </div>

                <div className="field">
                  <label htmlFor="prof-state">State / UT</label>
                  <input
                    id="prof-state"
                    type="text"
                    value={stateCode}
                    onChange={(e) => setStateCode(e.target.value)}
                    placeholder="Delhi"
                    required
                  />
                  {fieldErrors.State?.[0] && (
                    <span className="field-error">{fieldErrors.State[0]}</span>
                  )}
                </div>

                <div className="field">
                  <label htmlFor="prof-postal">PIN Code</label>
                  <input
                    id="prof-postal"
                    type="text"
                    inputMode="numeric"
                    maxLength={6}
                    className="tabular-nums"
                    value={postalCode}
                    onChange={(e) => setPostalCode(e.target.value)}
                    placeholder="110001"
                    required
                  />
                  {fieldErrors.PostalCode?.[0] && (
                    <span className="field-error">{fieldErrors.PostalCode[0]}</span>
                  )}
                </div>

                <div className="field">
                  <label htmlFor="prof-employment">Employment status</label>
                  <select
                    id="prof-employment"
                    value={employmentStatus}
                    onChange={(e) => setEmploymentStatus(e.target.value)}
                  >
                    {EMPLOYMENT_OPTIONS.map((option) => (
                      <option key={option} value={option}>
                        {option}
                      </option>
                    ))}
                  </select>
                </div>

                <div className="field">
                  <label htmlFor="prof-income">Annual Income (INR)</label>
                  <div className="input-prefix-wrap">
                    <span className="input-prefix-symbol" aria-hidden="true">
                      ₹
                    </span>
                    <input
                      id="prof-income"
                      type="number"
                      min="0"
                      step="1000"
                      className="tabular-nums"
                      value={annualIncome}
                      onChange={(e) => setAnnualIncome(e.target.value)}
                      placeholder="600000"
                      required
                    />
                  </div>
                  {fieldErrors.AnnualIncome?.[0] && (
                    <span className="field-error">{fieldErrors.AnnualIncome[0]}</span>
                  )}
                </div>
              </div>
            </section>

            <div className="form-actions">
              <button type="submit" className="primary-button" disabled={saving}>
                <IconDeviceFloppy size={15} stroke={1.5} />
                <span>{saving ? 'Saving changes...' : 'Save profile'}</span>
              </button>
            </div>
          </form>
        )}
      </main>
    </div>
  )
}
