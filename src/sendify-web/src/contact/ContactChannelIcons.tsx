import type { ReactNode } from 'react'

import type { ContactChannel } from '../api/types.ts'

const iconClass = 'size-5 shrink-0'

function Icon({ children }: { children: ReactNode }) {
  return (
    <svg
      aria-hidden="true"
      viewBox="0 0 24 24"
      className={iconClass}
      fill="none"
      stroke="currentColor"
      strokeWidth="1.75"
    >
      {children}
    </svg>
  )
}

export function ContactChannelIcon({ channel }: { channel: ContactChannel }) {
  if (channel === 'Sms') {
    return (
      <Icon>
        <path d="M5 6.5h14v9.5H9.5L5 19.5V6.5Z" />
      </Icon>
    )
  }

  if (channel === 'Call') {
    return (
      <Icon>
        <path d="M7.5 4.5h3l1 3.5-2 1.25a11 11 0 0 0 5.25 5.25L16 12.5l3.5 1v3A1.5 1.5 0 0 1 18 18 13.5 13.5 0 0 1 6 6a1.5 1.5 0 0 1 1.5-1.5Z" />
      </Icon>
    )
  }

  if (channel === 'WhatsApp') {
    return (
      <Icon>
        <path d="M12 4.5a7.5 7.5 0 0 0-6.4 11.4L4.5 19.5l3.7-1A7.5 7.5 0 1 0 12 4.5Z" />
        <path d="M9.2 9.4c.2-.5.4-.5.7-.5h.5c.2 0 .4.1.5.4l.7 1.7c.1.2 0 .4-.1.6l-.4.5c-.1.1-.1.3 0 .5.4.7 1.1 1.4 1.8 1.8.2.1.4.1.5 0l.5-.4c.2-.1.4-.2.6-.1l1.7.7c.3.1.4.3.4.5v.5c0 .3 0 .5-.5.7-.5.2-1.2.3-2.4-.2-1.8-.8-3.3-2.3-4.1-4.1-.5-1.2-.4-1.9-.2-2.4Z" />
      </Icon>
    )
  }

  if (channel === 'Telegram') {
    return (
      <Icon>
        <path d="M4.5 11.2 19.5 5.5 16.8 18.5 12 14.8 9.8 17v-3.2L16 9.2 8.6 13.4 4.5 11.2Z" />
      </Icon>
    )
  }

  return (
    <Icon>
      <rect x="4.5" y="6.5" width="15" height="11" rx="1.5" />
      <path d="m5.5 8 6.5 5 6.5-5" />
    </Icon>
  )
}
