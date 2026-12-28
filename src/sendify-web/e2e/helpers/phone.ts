export type PolishPhone = {
  nationalNumber: string
  e164: string
  last4: string
}

let sequence = 0

/** Unique Polish mobile number so OTP rate limits do not collide across tests. */
export function uniquePolishPhone(): PolishPhone {
  sequence += 1
  const worker = process.env.TEST_WORKER_INDEX ?? '0'
  const entropy = `${Date.now()}${worker}${sequence}${Math.floor(Math.random() * 1_000_000)}`.replace(/\D/g, '')
  const nationalNumber = `5${entropy.slice(-8).padStart(8, '0')}`

  return {
    nationalNumber,
    e164: `+48${nationalNumber}`,
    last4: nationalNumber.slice(-4),
  }
}

export function unusedOtp(actualCode: string): string {
  return actualCode === '000000' ? '000001' : '000000'
}
