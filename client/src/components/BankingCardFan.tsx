import { useId } from 'react'
import { IconWifi } from '@tabler/icons-react'
import crestlineMark from '../assets/crestline-mark.svg'

export interface BankingCardProps {
  name: string
  tierLabel: string
  maskedNumber: string
  rateLabel: string
  variant: 'cashback' | 'core' | 'private'
  className?: string
}

export function BankingCard({
  name,
  tierLabel,
  maskedNumber,
  rateLabel,
  variant,
  className = '',
}: BankingCardProps) {
  const uid = useId().replace(/:/g, '')
  const gradMain = `wave-main-${uid}`
  const gradLime = `wave-lime-${uid}`

  return (
    <div className={`bank-card bank-card-${variant} ${className}`}>
      <svg
        className="bank-card-waves"
        viewBox="0 0 360 220"
        preserveAspectRatio="none"
        aria-hidden="true"
      >
        <defs>
          <linearGradient id={gradMain} x1="0%" y1="100%" x2="100%" y2="0%">
            <stop offset="0%" stopColor="#164234" stopOpacity="0.95" />
            <stop offset="60%" stopColor="#1A4D3A" stopOpacity="0.7" />
            <stop offset="100%" stopColor="#4E8A42" stopOpacity="0.45" />
          </linearGradient>
          <linearGradient id={gradLime} x1="10%" y1="90%" x2="95%" y2="10%">
            <stop offset="0%" stopColor="#4E8A42" stopOpacity="0.4" />
            <stop offset="55%" stopColor="#8EC23B" stopOpacity="0.65" />
            <stop offset="100%" stopColor="#D4F039" stopOpacity="0.9" />
          </linearGradient>
        </defs>

        {variant === 'cashback' && (
          <>
            <path
              d="M-10,165 C75,115 160,185 245,110 C295,65 335,45 375,30 L375,235 L-10,235 Z"
              fill={`url(#${gradMain})`}
            />
            <path
              d="M35,235 C120,175 185,180 250,120 C300,75 335,68 375,55 L375,105 C320,122 280,150 225,188 C170,226 110,235 35,235 Z"
              fill={`url(#${gradLime})`}
            />
          </>
        )}

        {variant === 'core' && (
          <>
            <path
              d="M-15,130 C60,175 145,85 235,120 C295,142 330,90 375,60 L375,235 L-15,235 Z"
              fill={`url(#${gradMain})`}
            />
            <path
              d="M-15,185 C85,155 155,110 245,140 C305,160 340,125 375,95 L375,142 C320,175 265,182 195,165 C120,145 55,195 -15,215 Z"
              fill={`url(#${gradLime})`}
            />
          </>
        )}

        {variant === 'private' && (
          <>
            <path
              d="M110,-15 C165,65 255,40 295,130 C320,185 350,205 375,215 L375,-15 Z"
              fill={`url(#${gradMain})`}
            />
            <path
              d="M160,-15 C205,52 268,48 310,128 C332,172 355,188 375,196 L375,158 C345,140 320,98 292,55 C265,15 225,-5 190,-15 Z"
              fill={`url(#${gradLime})`}
            />
          </>
        )}
      </svg>

      <div className="bank-card-grain" aria-hidden="true" />

      <div className="bank-card-inner">
        <div className="bank-card-top">
          <div className="bank-card-brand">
            <img src={crestlineMark} alt="" className="bank-card-mark" />
            <div>
              <div className="bank-card-name font-display">{name}</div>
              <div className="bank-card-tier">{tierLabel}</div>
            </div>
          </div>
          <span className="bank-card-contactless" aria-hidden="true">
            <IconWifi size={18} stroke={1.5} />
          </span>
        </div>

        <div className="bank-card-mid">
          <svg width="36" height="26" viewBox="0 0 36 26" aria-hidden="true" className="bank-card-chip">
            <rect
              x="0.75"
              y="0.75"
              width="34.5"
              height="24.5"
              rx="4.5"
              fill="rgba(212, 240, 57, 0.14)"
              stroke="rgba(212, 240, 57, 0.48)"
              strokeWidth="1.2"
            />
            <line x1="12" y1="1" x2="12" y2="25" stroke="rgba(212, 240, 57, 0.35)" strokeWidth="1" />
            <line x1="24" y1="1" x2="24" y2="25" stroke="rgba(212, 240, 57, 0.35)" strokeWidth="1" />
            <line x1="1" y1="13" x2="35" y2="13" stroke="rgba(212, 240, 57, 0.35)" strokeWidth="1" />
          </svg>
        </div>

        <div className="bank-card-bottom">
          <div className="bank-card-number mono tabular-nums">{maskedNumber}</div>
          <div className="bank-card-rate tabular-nums">{rateLabel}</div>
        </div>
      </div>
    </div>
  )
}

export function BankingCardFan() {
  return (
    <div className="card-fan" role="img" aria-label="Crestline retail banking card lineup">
      <BankingCard
        name="Crestline Cashback"
        tierLabel="REWARDS CREDIT"
        maskedNumber="4532 •••• •••• 8814"
        rateLabel="18.99% APR"
        variant="cashback"
        className="card-fan-left"
      />
      <BankingCard
        name="Crestline Core"
        tierLabel="SAVINGS & CHECKING"
        maskedNumber="4532 •••• •••• 4109"
        rateLabel="4.15% p.a."
        variant="core"
        className="card-fan-center"
      />
      <BankingCard
        name="Crestline Private"
        tierLabel="FIXED LENDING"
        maskedNumber="4532 •••• •••• 7730"
        rateLabel="10.49% APR"
        variant="private"
        className="card-fan-right"
      />
    </div>
  )
}
