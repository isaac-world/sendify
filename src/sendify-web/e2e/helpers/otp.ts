import { existsSync, readFileSync, statSync } from 'node:fs'

import { assertNonProductionOtpAccess, otpLogPath, usesRemoteBaseUrl } from './env.ts'

const developmentOtpLine = /Development OTP for phone ending (\d{4}) is (\d{6})/g

export function otpLogCursor(): number {
  assertNonProductionOtpAccess()
  const path = otpLogPath()
  if (!existsSync(path)) {
    return 0
  }

  return statSync(path).size
}

export async function readDevelopmentOtp(
  last4: string,
  options: { afterByte?: number; timeoutMs?: number } = {},
): Promise<string> {
  assertNonProductionOtpAccess()

  const path = otpLogPath()
  if (usesRemoteBaseUrl() && !process.env.E2E_OTP_LOG_PATH?.trim()) {
    throw new Error(
      'E2E_BASE_URL is set. Point E2E_OTP_LOG_PATH at a Development API log. Production OTP codes are never read.',
    )
  }

  const afterByte = options.afterByte ?? 0
  const timeoutMs = options.timeoutMs ?? 15_000
  const deadline = Date.now() + timeoutMs

  while (Date.now() < deadline) {
    const code = latestCodeAfter(path, last4, afterByte)
    if (code) {
      return code
    }

    await delay(100)
  }

  throw new Error(
    `No Development OTP for phone ending ${last4} appeared in ${path}. The API must run as Development and write that log. The HTTP response never contains the code.`,
  )
}

function latestCodeAfter(path: string, last4: string, afterByte: number): string | undefined {
  if (!existsSync(path)) {
    return undefined
  }

  const contents = readFileSync(path, 'utf8')
  const slice = contents.slice(Math.min(afterByte, contents.length))
  let match: RegExpExecArray | null
  let latest: string | undefined
  developmentOtpLine.lastIndex = 0

  while ((match = developmentOtpLine.exec(slice)) !== null) {
    if (match[1] === last4) {
      latest = match[2]
    }
  }

  return latest
}

function delay(ms: number): Promise<void> {
  return new Promise((resolve) => {
    setTimeout(resolve, ms)
  })
}
