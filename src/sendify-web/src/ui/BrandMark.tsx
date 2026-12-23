type BrandMarkProps = {
  className?: string
}

export function BrandMark({ className = 'size-8' }: BrandMarkProps) {
  return (
    <svg aria-hidden="true" viewBox="0 0 32 32" className={className}>
      <rect width="32" height="32" rx="8" className="fill-accent" />
      <path
        d="M9 10.5 23 16 9 21.5l3.2-5.5z"
        fill="none"
        className="stroke-on-accent"
        strokeWidth="2"
        strokeLinejoin="round"
      />
      <path d="M12.2 16H23" className="stroke-on-accent" strokeWidth="1.8" strokeLinecap="round" />
    </svg>
  )
}
