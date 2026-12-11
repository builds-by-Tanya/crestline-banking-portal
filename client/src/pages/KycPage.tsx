import { useCallback, useEffect, useState, type DragEvent, type FormEvent } from 'react'
import {
  IconAlertCircle,
  IconCheck,
  IconExternalLink,
  IconFileUpload,
  IconTrash,
} from '@tabler/icons-react'
import { Header } from '../components/Header'
import { applicationsApi, kycApi } from '../lib/api'
import {
  ApiError,
  type KycDocument,
  type KycDocumentType,
  type KycStatus,
  type ProductApplication,
} from '../types/api'

const DOCUMENT_TYPES: Array<{ value: KycDocumentType; label: string }> = [
  { value: 'Passport', label: 'Passport' },
  { value: 'NationalId', label: 'National ID' },
  { value: 'DriversLicense', label: "Driver's License" },
  { value: 'AddressProof', label: 'Proof of Address' },
  { value: 'IncomeProof', label: 'Proof of Income' },
]

const DOC_TYPE_LABELS: Record<KycDocumentType, string> = {
  Passport: 'Passport',
  NationalId: 'National ID',
  DriversLicense: "Driver's License",
  AddressProof: 'Proof of Address',
  IncomeProof: 'Proof of Income',
}

const STATUS_LABELS: Record<KycStatus, string> = {
  NotSubmitted: 'Not Submitted',
  Pending: 'Pending',
  Verified: 'Verified',
  Rejected: 'Rejected',
}

const MAX_FILE_BYTES = 5 * 1024 * 1024
const ALLOWED_EXTENSIONS = ['.pdf', '.jpg', '.jpeg', '.png']

function formatBytes(bytes: number): string {
  if (bytes >= 1024 * 1024) {
    return `${(bytes / (1024 * 1024)).toFixed(1)} MB`
  }
  return `${Math.max(1, Math.round(bytes / 1024))} KB`
}

function formatDate(iso: string): string {
  const date = new Date(iso)
  if (Number.isNaN(date.getTime())) return iso
  return date.toLocaleDateString(undefined, {
    year: 'numeric',
    month: 'short',
    day: '2-digit',
  })
}

export function KycPage() {
  const [documents, setDocuments] = useState<KycDocument[]>([])
  const [applications, setApplications] = useState<ProductApplication[]>([])
  const [loading, setLoading] = useState(true)
  const [loadError, setLoadError] = useState('')

  const [documentType, setDocumentType] = useState<KycDocumentType>('Passport')
  const [applicationId, setApplicationId] = useState('')
  const [selectedFile, setSelectedFile] = useState<File | null>(null)
  const [dragActive, setDragActive] = useState(false)
  const [inputKey, setInputKey] = useState(0)

  const [uploading, setUploading] = useState(false)
  const [uploadError, setUploadError] = useState('')
  const [uploadSuccess, setUploadSuccess] = useState('')
  const [busyDocId, setBusyDocId] = useState<string | null>(null)

  const loadData = useCallback(async () => {
    const [docs, apps] = await Promise.all([
      kycApi.list(),
      applicationsApi.mine().catch(() => []),
    ])
    setDocuments(docs)
    setApplications(apps)
  }, [])

  useEffect(() => {
    let cancelled = false
    setLoading(true)
    loadData()
      .catch((err) => {
        if (!cancelled) {
          setLoadError(err instanceof ApiError ? err.detail : 'Unable to load KYC documents.')
        }
      })
      .finally(() => {
        if (!cancelled) setLoading(false)
      })

    return () => {
      cancelled = true
    }
  }, [loadData])

  const handleFileChange = (file: File | null) => {
    setUploadError('')
    setUploadSuccess('')
    if (!file) {
      setSelectedFile(null)
      return
    }

    const lower = file.name.toLowerCase()
    const validExt = ALLOWED_EXTENSIONS.some((ext) => lower.endsWith(ext))
    if (!validExt) {
      setUploadError('Only PDF, JPG, JPEG, or PNG files are allowed.')
      setSelectedFile(null)
      return
    }

    if (file.size <= 0 || file.size > MAX_FILE_BYTES) {
      setUploadError('File must be non-empty and under 5 MB.')
      setSelectedFile(null)
      return
    }

    setSelectedFile(file)
  }

  const handleDragOver = (event: DragEvent<HTMLDivElement>) => {
    event.preventDefault()
    if (!dragActive) setDragActive(true)
  }

  const handleDragLeave = (event: DragEvent<HTMLDivElement>) => {
    event.preventDefault()
    setDragActive(false)
  }

  const handleDrop = (event: DragEvent<HTMLDivElement>) => {
    event.preventDefault()
    setDragActive(false)
    const droppedFile = event.dataTransfer.files?.[0] ?? null
    handleFileChange(droppedFile)
  }

  const handleUpload = async (event: FormEvent) => {
    event.preventDefault()
    setUploadError('')
    setUploadSuccess('')

    if (!selectedFile) {
      setUploadError('Select a PDF, JPG, or PNG file to upload.')
      return
    }

    const formData = new FormData()
    formData.append('File', selectedFile)
    formData.append('DocumentType', documentType)
    if (applicationId) {
      formData.append('ProductApplicationId', applicationId)
    }

    setUploading(true)
    try {
      const created = await kycApi.upload(formData)
      setDocuments((prev) => [created, ...prev])
      setSelectedFile(null)
      setInputKey((k) => k + 1)
      setUploadSuccess(`Uploaded ${created.originalFileName}.`)
    } catch (err) {
      setUploadError(err instanceof ApiError ? err.detail : 'Document upload failed.')
    } finally {
      setUploading(false)
    }
  }

  const handleView = async (docId: string) => {
    setBusyDocId(docId)
    setUploadError('')
    try {
      const { url } = await kycApi.getDownloadUrl(docId)
      window.open(url, '_blank', 'noopener,noreferrer')
    } catch (err) {
      setUploadError(
        err instanceof ApiError ? err.detail : 'Unable to generate document link.',
      )
    } finally {
      setBusyDocId(null)
    }
  }

  const handleRemove = async (docId: string) => {
    setBusyDocId(docId)
    setUploadError('')
    try {
      await kycApi.remove(docId)
      setDocuments((prev) => prev.filter((d) => d.id !== docId))
    } catch (err) {
      setUploadError(err instanceof ApiError ? err.detail : 'Unable to remove document.')
    } finally {
      setBusyDocId(null)
    }
  }

  return (
    <div className="app-shell">
      <Header />

      <main className="main-container">
        <div className="page-header">
          <div>
            <h1 className="page-title">KYC Document Center</h1>
            <p className="page-subtitle">
              Upload identity, address, and income verification records for review.
            </p>
          </div>
        </div>

        <div className="kyc-layout">
          <section className="surface-card">
            <h2 className="card-title">Upload Document</h2>

            {uploadError && (
              <div className="alert alert-error" role="alert">
                <IconAlertCircle size={16} stroke={1.5} />
                <span>{uploadError}</span>
              </div>
            )}

            {uploadSuccess && (
              <div className="alert alert-success" role="status">
                <IconCheck size={16} stroke={1.5} />
                <span>{uploadSuccess}</span>
              </div>
            )}

            <form className="form-stack" onSubmit={handleUpload} noValidate>
              <div className="field">
                <label htmlFor="kyc-doc-type">Document type</label>
                <select
                  id="kyc-doc-type"
                  value={documentType}
                  onChange={(e) => setDocumentType(e.target.value as KycDocumentType)}
                >
                  {DOCUMENT_TYPES.map((t) => (
                    <option key={t.value} value={t.value}>
                      {t.label}
                    </option>
                  ))}
                </select>
              </div>

              <div className="field">
                <label htmlFor="kyc-app-link">Link to application (optional)</label>
                <select
                  id="kyc-app-link"
                  value={applicationId}
                  onChange={(e) => setApplicationId(e.target.value)}
                >
                  <option value="">General profile verification</option>
                  {applications.map((app) => (
                    <option key={app.id} value={app.id}>
                      {app.referenceNumber} - {app.productName}
                    </option>
                  ))}
                </select>
              </div>

              <div className="field">
                <label htmlFor="kyc-file-input">Document file</label>
                <div
                  className={`file-dropzone ${dragActive ? 'drag-active' : ''}`}
                  onDragOver={handleDragOver}
                  onDragLeave={handleDragLeave}
                  onDrop={handleDrop}
                >
                  <input
                    key={inputKey}
                    id="kyc-file-input"
                    type="file"
                    accept=".pdf,.jpg,.jpeg,.png"
                    onChange={(e) => handleFileChange(e.target.files?.[0] ?? null)}
                  />
                  <p className="dropzone-hint tabular-nums">
                    PDF, JPG, PNG &middot; Max 5 MB
                    {selectedFile && (
                      <span className="selected-file tabular-nums">
                        {' '}
                        &middot; Selected: {selectedFile.name} ({formatBytes(selectedFile.size)})
                      </span>
                    )}
                  </p>
                </div>
              </div>

              <button type="submit" className="primary-button full-width" disabled={uploading}>
                <IconFileUpload size={15} stroke={1.5} />
                <span>{uploading ? 'Uploading document...' : 'Upload document'}</span>
              </button>
            </form>
          </section>

          <section className="surface-card table-card">
            <div style={{ padding: '20px 20px 12px 20px' }}>
              <h2 className="card-title" style={{ margin: 0 }}>
                Uploaded Documents
              </h2>
            </div>

            {loading && (
              <div style={{ padding: '0 20px 20px 20px' }}>
                <span className="muted-text">Loading documents...</span>
              </div>
            )}

            {loadError && (
              <div style={{ padding: '0 20px 20px 20px' }}>
                <div className="alert alert-error" role="alert">
                  <IconAlertCircle size={16} stroke={1.5} />
                  <span>{loadError}</span>
                </div>
              </div>
            )}

            {!loading && !loadError && documents.length === 0 && (
              <div style={{ padding: '0 20px 20px 20px' }}>
                <span className="muted-text">No KYC documents uploaded yet.</span>
              </div>
            )}

            {!loading && !loadError && documents.length > 0 && (
              <table className="data-table">
                <thead>
                  <tr>
                    <th>Document Type</th>
                    <th>File Name</th>
                    <th>Size</th>
                    <th>Uploaded</th>
                    <th>Status</th>
                    <th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  {documents.map((doc) => (
                    <tr key={doc.id}>
                      <td>
                        <div className="table-primary-text">
                          {DOC_TYPE_LABELS[doc.documentType] ?? doc.documentType}
                        </div>
                        {doc.applicationReferenceNumber && (
                          <div className="table-secondary-text mono tabular-nums">
                            {doc.applicationReferenceNumber}
                          </div>
                        )}
                      </td>
                      <td className="file-name-cell">{doc.originalFileName}</td>
                      <td className="tabular-nums">{formatBytes(doc.fileSizeBytes)}</td>
                      <td className="tabular-nums">{formatDate(doc.uploadedAt)}</td>
                      <td>
                        <span className={`status-badge status-${doc.status.toLowerCase()}`}>
                          {STATUS_LABELS[doc.status] ?? doc.status}
                        </span>
                      </td>
                      <td>
                        <div className="row-actions">
                          <button
                            type="button"
                            className="secondary-button"
                            disabled={busyDocId === doc.id}
                            onClick={() => void handleView(doc.id)}
                          >
                            <IconExternalLink size={14} stroke={1.5} />
                            <span>View</span>
                          </button>
                          {doc.status === 'Pending' && (
                            <button
                              type="button"
                              className="secondary-button danger-button"
                              disabled={busyDocId === doc.id}
                              onClick={() => void handleRemove(doc.id)}
                            >
                              <IconTrash size={14} stroke={1.5} />
                              <span>Remove</span>
                            </button>
                          )}
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </section>
        </div>
      </main>
    </div>
  )
}
