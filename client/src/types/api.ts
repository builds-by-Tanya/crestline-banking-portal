export type UserRole = 'Customer' | 'SupportAgent' | 'Admin'

export type KycStatus = 'NotSubmitted' | 'Pending' | 'Verified' | 'Rejected'

export interface UserSummary {
  id: string
  email: string
  role: UserRole
  firstName: string
  lastName: string
  isActive: boolean
  createdAt: string
}

export interface AuthResponse {
  accessToken: string
  expiresAt: string
  user: UserSummary
}

export interface RegisterPayload {
  firstName: string
  lastName: string
  email: string
  phoneNumber: string
  password: string
}

export interface LoginPayload {
  email: string
  password: string
}

export interface CustomerProfile {
  id: string
  userId: string
  email: string
  firstName: string
  lastName: string
  phoneNumber: string
  dateOfBirth: string | null
  addressLine1: string
  city: string
  state: string
  postalCode: string
  employmentStatus: string
  annualIncome: number
  kycStatus: KycStatus
  updatedAt: string
}

export interface UpdateProfilePayload {
  firstName: string
  lastName: string
  phoneNumber: string
  dateOfBirth: string
  addressLine1: string
  city: string
  state: string
  postalCode: string
  employmentStatus: string
  annualIncome: number
}

export interface ProblemDetails {
  type?: string
  title?: string
  status?: number
  detail?: string
  errors?: Record<string, string[]>
}

export class ApiError extends Error {
  status: number
  detail: string
  fieldErrors: Record<string, string[]>

  constructor(
    status: number,
    message: string,
    detail = '',
    fieldErrors: Record<string, string[]> = {},
  ) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.detail = detail || message
    this.fieldErrors = fieldErrors
  }
}
