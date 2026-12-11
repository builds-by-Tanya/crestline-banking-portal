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

export type NotificationType =
  | 'ApplicationSubmitted'
  | 'ApplicationUnderReview'
  | 'ApplicationApproved'
  | 'ApplicationRejected'
  | 'KycStatusUpdated'

export type EmailDeliveryStatus =
  | 'NotAttempted'
  | 'Sent'
  | 'Failed'
  | 'SimulatedLocal'

export type TicketCategory =
  | 'AccountAccess'
  | 'ApplicationStatus'
  | 'KycVerification'
  | 'ProductInquiry'
  | 'BillingOrFees'
  | 'General'

export type TicketPriority = 'Low' | 'Normal' | 'High' | 'Urgent'

export type TicketStatus =
  | 'Open'
  | 'InProgress'
  | 'WaitingOnCustomer'
  | 'Resolved'
  | 'Closed'

export type SentimentLabel = 'Positive' | 'Neutral' | 'Negative' | 'Mixed'

export type ResponseTone = 'Standard' | 'Concise' | 'DeEscalation'

export interface CreateTicketPayload {
  subject: string
  category: TicketCategory
  message: string
  productApplicationId: string | null
}

export interface TicketMessage {
  id: string
  senderUserId: string
  senderName: string
  senderRole: string
  body: string
  isInternalNote: boolean
  createdAt: string
}

export interface NextBestAction {
  title: string
  rationale: string
  actionType: string
  priority: string
}

export interface TicketAiAnalysis {
  id: string
  summary: string
  sentiment: SentimentLabel
  positiveScore: number
  negativeScore: number
  neutralScore: number
  mixedScore: number
  suggestedResponse: string
  responseTone: ResponseTone
  nextBestActions: NextBestAction[]
  modelProvider: string
  analyzedAt: string
}

export interface SupportTicketListItem {
  id: string
  ticketNumber: string
  subject: string
  category: TicketCategory
  priority: TicketPriority
  status: TicketStatus
  customerName: string
  customerEmail: string
  productApplicationId: string | null
  applicationReferenceNumber: string | null
  latestSentiment: SentimentLabel | null
  messageCount: number
  createdAt: string
  updatedAt: string
}

export interface SupportTicketDetail {
  id: string
  ticketNumber: string
  customerUserId: string
  customerName: string
  customerEmail: string
  customerPhoneNumber: string
  customerKycStatus: KycStatus
  assignedAgentUserId: string | null
  productApplicationId: string | null
  applicationReferenceNumber: string | null
  applicationProductName: string | null
  applicationStatus: ApplicationStatus | null
  applicationRequestedAmount: number | null
  subject: string
  category: TicketCategory
  priority: TicketPriority
  status: TicketStatus
  createdAt: string
  updatedAt: string
  messages: TicketMessage[]
  latestAnalysis: TicketAiAnalysis | null
}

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
  requireStaffDomain?: boolean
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

export interface ApplicationStatusHistoryItem {
  id: string
  fromStatus: ApplicationStatus | null
  toStatus: ApplicationStatus
  changedByUserId: string
  changedByRole: string
  notes: string | null
  changedAt: string
}

export interface ProductApplicationDetail {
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
  decisionNotes: string | null
  reviewedAt: string | null
  submittedAt: string
  updatedAt: string
  statusHistory: ApplicationStatusHistoryItem[]
  kycDocuments: KycDocument[]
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

export interface ReviewApplicationListItem {
  id: string
  referenceNumber: string
  userId: string
  customerName: string
  customerEmail: string
  productCode: string
  productName: string
  productCategory: ProductCategory
  requestedAmount: number | null
  status: ApplicationStatus
  customerKycStatus: KycStatus
  kycDocumentCount: number
  submittedAt: string
  updatedAt: string
}

export interface ReviewApplicationDetail {
  application: ProductApplicationDetail
  customerProfile: CustomerProfile
  customerKycDocuments: KycDocument[]
}

export interface ReviewDecisionResult {
  application: ProductApplicationDetail
  emailDeliveryStatus: EmailDeliveryStatus
}

export interface NotificationItem {
  id: string
  productApplicationId: string | null
  type: NotificationType
  title: string
  message: string
  isRead: boolean
  emailDeliveryStatus: EmailDeliveryStatus
  createdAt: string
  readAt: string | null
}

export interface NotificationListResponse {
  notifications: NotificationItem[]
  unreadCount: number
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
