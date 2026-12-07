export type UserRole = 'Customer' | 'SupportAgent' | 'Admin'

export type KycStatus = 'NotSubmitted' | 'Pending' | 'Verified' | 'Rejected'

export type ProductCategory =
  | 'SavingsAccount'
  | 'CheckingAccount'
  | 'CreditCard'
  | 'PersonalLoan'
  | 'TermDeposit'

export type ApplicationStatus = 'Submitted' | 'UnderReview' | 'Approved' | 'Rejected'

export type KycDocumentType =
  | 'Passport'
  | 'NationalId'
  | 'DriversLicense'
  | 'AddressProof'
  | 'IncomeProof'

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

export interface BankingProduct {
  id: string
  code: string
  name: string
  category: ProductCategory
  description: string
  interestRateApr: number
  minAnnualIncome: number
  eligibilityNotes: string
  requiresRequestedAmount: boolean
  isActive: boolean
}

export interface CreateApplicationPayload {
  bankingProductId: string
  requestedAmount: number | null
  purpose: string | null
}

export interface ProductApplication {
  id: string
  referenceNumber: string
  userId: string
  bankingProductId: string
  productCode: string
  productName: string
  productCategory: ProductCategory
  requestedAmount: number | null
  purpose: string | null
  status: ApplicationStatus
  kycDocumentCount: number
  submittedAt: string
  updatedAt: string
}

export interface KycDocument {
  id: string
  productApplicationId: string | null
  applicationReferenceNumber: string | null
  documentType: KycDocumentType
  originalFileName: string
  contentType: string
  fileSizeBytes: number
  status: KycStatus
  uploadedAt: string
}

export interface KycDownloadUrl {
  url: string
  expiresAt: string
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
