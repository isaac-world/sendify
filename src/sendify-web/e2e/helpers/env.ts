import { dirname, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'

const helpersDir = dirname(fileURLToPath(import.meta.url))

export const webRoot = resolve(helpersDir, '../..')
export const defaultOtpLogPath = resolve(webRoot, 'e2e/.otp-api.log')
export const localWebBaseUrl = 'http://127.0.0.1:5173'
export const localApiBaseUrl = 'http://127.0.0.1:5048'

export function remoteBaseUrl(): string | undefined {
  const value = process.env.E2E_BASE_URL?.trim()
  return value ? value.replace(/\/$/, '') : undefined
}

export function usesRemoteBaseUrl(): boolean {
  return remoteBaseUrl() !== undefined
}

export function webBaseUrl(): string {
  return remoteBaseUrl() ?? localWebBaseUrl
}

export function otpLogPath(): string {
  const configured = process.env.E2E_OTP_LOG_PATH?.trim()
  return configured ? resolve(configured) : defaultOtpLogPath
}

export function isProductionEnvironment(value: string | undefined): boolean {
  return value?.trim().toLowerCase() === 'production'
}

export function assertNonProductionOtpAccess(): void {
  if (isProductionEnvironment(process.env.ASPNETCORE_ENVIRONMENT) || isProductionEnvironment(process.env.DOTNET_ENVIRONMENT)) {
    throw new Error('OTP log reading is disabled when ASPNETCORE_ENVIRONMENT or DOTNET_ENVIRONMENT is Production.')
  }

  if (isProductionEnvironment(process.env.E2E_TARGET_ENVIRONMENT)) {
    throw new Error('OTP log reading is disabled when E2E_TARGET_ENVIRONMENT is Production.')
  }
}
