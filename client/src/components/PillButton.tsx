import type { ButtonHTMLAttributes, ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { IconArrowUpRight } from '@tabler/icons-react'

interface PillButtonBaseProps {
  variant?: 'primary' | 'secondary'
  children: ReactNode
  fullWidth?: boolean
  className?: string
  showArrow?: boolean
}

type PillButtonAsLink = PillButtonBaseProps & {
  to: string
  onClick?: () => void
}

type PillButtonAsButton = PillButtonBaseProps &
  Omit<ButtonHTMLAttributes<HTMLButtonElement>, 'children' | 'className'> & {
    to?: undefined
  }

export type PillButtonProps = PillButtonAsLink | PillButtonAsButton

export function PillButton(props: PillButtonProps) {
  const {
    variant = 'primary',
    children,
    fullWidth = false,
    className = '',
    showArrow = true,
  } = props

  const classes = [
    'pill-btn',
    variant === 'primary' ? 'pill-btn-primary' : 'pill-btn-secondary',
    fullWidth ? 'pill-btn-full' : '',
    className,
  ]
    .filter(Boolean)
    .join(' ')

  const content = (
    <>
      <span>{children}</span>
      {showArrow &&
        (variant === 'primary' ? (
          <IconArrowUpRight size={16} stroke={1.75} className="pill-btn-arrow-plain" />
        ) : (
          <span className="pill-btn-badge" aria-hidden="true">
            <IconArrowUpRight size={14} stroke={1.75} />
          </span>
        ))}
    </>
  )

  if ('to' in props && props.to !== undefined) {
    return (
      <Link to={props.to} className={classes} onClick={props.onClick}>
        {content}
      </Link>
    )
  }

  const {
    variant: _variant,
    children: _children,
    fullWidth: _fullWidth,
    className: _className,
    showArrow: _showArrow,
    type = 'button',
    ...rest
  } = props

  return (
    <button type={type} className={classes} {...rest}>
      {content}
    </button>
  )
}
