import {
  ApiError,
  type AuthResponse,
  type BankingProduct,
  type CreateApplicationPayload,
  type CustomerProfile,
  type KycDocument,
  type KycDownloadUrl,
  type LoginPayload,
  type ProblemDetails,
  type ProductApplication,
  type ProductCategory,
  type RegisterPayload,
  type UpdateProfilePayload,
  type UserSummary,
} from '../types/api'

export const API_BASE_URL =
  import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5021'

const TOKEN_STORAGE_KEY = 'crestline_access_token'

export function getStoredToken(): string | null {
  return localStorage.getItem(TOKEN_STORAGE_KEY)
}

export function setStoredToken(token: string | null): void {
  if (token) {
    localStorage.setItem(TOKEN_STORAGE_KEY, token)
  } else {
    localStorage.removeItem(TOKEN_STORAGE_KEY)
  }
}

async function parseProblemDetails(response: Response): Promise<ApiError> {
  try {
    const body = (await response.json()) as ProblemDetails
    const fieldErrors = body.errors ?? {}
    const firstFieldError = Object.values(fieldErrors).flat()[0]
    const message =
      body.detail || firstFieldError || body.title || `Request failed (${response.status})`
    return new ApiError(response.status, message, body.detail ?? message, fieldErrors)
  } catch {
    return new ApiError(response.status, `Request failed with status ${response.status}`)
  }
}

export async function apiFetch<T>(
  path: string,
  options: RequestInit = {},
): Promise<T> {
  const token = getStoredToken()
  const headers = new Headers(options.headers)
  const isFormData = options.body instanceof FormData

  if (!isFormData && !headers.has('Content-Type') && options.body) {
    headers.set('Content-Type', 'application/json')
  }
  if (token && !headers.has('Authorization')) {
    headers.set('Authorization', `Bearer ${token}`)
  }

  let response: Response
  try {
    response = await fetch(`${API_BASE_URL}${path}`, {
      ...options,
      headers,
    })
  } catch {
    throw new ApiError(0, 'Unable to reach the Crestline API server.')
  }

  if (!response.ok) {
    throw await parseProblemDetails(response)
  }

  if (response.status === 204) {
    return undefined as T
  }

  return (await response.json()) as T
}

export const authApi = {
  register: (payload: RegisterPayload) =>
    apiFetch<AuthResponse>('/api/auth/register', {
      method: 'POST',
      body: JSON.stringify(payload),
    }),
  login: (payload: LoginPayload) =>
    apiFetch<AuthResponse>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify(payload),
    }),
  me: () => apiFetch<UserSummary>('/api/auth/me'),
}

export const profileApi = {
  get: () => apiFetch<CustomerProfile>('/api/profile'),
  update: (payload: UpdateProfilePayload) =>
    apiFetch<CustomerProfile>('/api/profile', {
      method: 'PUT',
      body: JSON.stringify(payload),
    }),
}

export const productsApi = {
  list: (category?: ProductCategory) =>
    apiFetch<BankingProduct[]>(
      category ? `/api/products?category=${encodeURIComponent(category)}` : '/api/products',
    ),
  get: (id: string) => apiFetch<BankingProduct>(`/api/products/${encodeURIComponent(id)}`),
}

export const applicationsApi = {
  create: (payload: CreateApplicationPayload) =>
    apiFetch<ProductApplication>('/api/applications', {
      method: 'POST',
      body: JSON.stringify(payload),
    }),
  mine: () => apiFetch<ProductApplication[]>('/api/applications/mine'),
  get: (id: string) =>
    apiFetch<ProductApplication>(`/api/applications/${encodeURIComponent(id)}`),
}

export const kycApi = {
  upload: (formData: FormData) =>
    apiFetch<KycDocument>('/api/kyc/upload', {
      method: 'POST',
      body: formData,
    }),
  list: () => apiFetch<KycDocument[]>('/api/kyc/documents'),
  getDownloadUrl: (id: string) =>
    apiFetch<KycDownloadUrl>(`/api/kyc/documents/${encodeURIComponent(id)}/download-url`),
  remove: (id: string) =>
    apiFetch<void>(`/api/kyc/documents/${encodeURIComponent(id)}`, {
      method: 'DELETE',
    }),
}
