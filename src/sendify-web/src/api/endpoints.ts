import { apiRequest } from './client.ts'
import type {
  ContactEventResponse,
  CreateContactEventRequest,
  PostSendRequestBody,
  PostTripBody,
  SendOtpResponse,
  SendRequestResponse,
  TelegramAuthResponse,
  TokenResponse,
  TripResponse,
  TripStatus,
} from './types.ts'

export function sendRegistrationOtp(phoneNumber: string): Promise<SendOtpResponse> {
  return apiRequest<SendOtpResponse>('/api/v1/auth/otp/send', {
    method: 'POST',
    body: { phoneNumber },
    anonymous: true,
  })
}

export function verifyRegistrationOtp(phoneNumber: string, code: string, initData?: string): Promise<TokenResponse> {
  return apiRequest<TokenResponse>('/api/v1/auth/otp/verify', {
    method: 'POST',
    body: initData ? { phoneNumber, code, initData } : { phoneNumber, code },
    anonymous: true,
    credentials: 'include',
  })
}

export function signInWithTelegram(initData: string): Promise<TelegramAuthResponse> {
  return apiRequest<TelegramAuthResponse>('/api/v1/auth/telegram', {
    method: 'POST',
    body: { initData },
    anonymous: true,
    credentials: 'include',
  })
}

export function logout(): Promise<void> {
  return apiRequest<void>('/api/v1/auth/logout', { method: 'POST', credentials: 'include' })
}

export function postTrip(body: PostTripBody): Promise<TripResponse> {
  return apiRequest<TripResponse>('/api/v1/trips', { method: 'POST', body })
}

export function listMyTrips(): Promise<TripResponse[]> {
  return apiRequest<TripResponse[]>('/api/v1/trips')
}

export function getTrip(id: string): Promise<TripResponse> {
  return apiRequest<TripResponse>(`/api/v1/trips/${encodeURIComponent(id)}`)
}

export function changeTripStatus(id: string, status: TripStatus): Promise<TripResponse> {
  return apiRequest<TripResponse>(`/api/v1/trips/${encodeURIComponent(id)}/status`, {
    method: 'PUT',
    body: { status },
  })
}

export function listTripMatches(id: string): Promise<SendRequestResponse[]> {
  return apiRequest<SendRequestResponse[]>(`/api/v1/trips/${encodeURIComponent(id)}/matches`)
}

export function postSendRequest(body: PostSendRequestBody): Promise<SendRequestResponse> {
  return apiRequest<SendRequestResponse>('/api/v1/send-requests', { method: 'POST', body })
}

export function listMySendRequests(): Promise<SendRequestResponse[]> {
  return apiRequest<SendRequestResponse[]>('/api/v1/send-requests')
}

export function getSendRequest(id: string): Promise<SendRequestResponse> {
  return apiRequest<SendRequestResponse>(`/api/v1/send-requests/${encodeURIComponent(id)}`)
}

export function closeSendRequest(id: string): Promise<SendRequestResponse> {
  return apiRequest<SendRequestResponse>(`/api/v1/send-requests/${encodeURIComponent(id)}/status`, {
    method: 'PUT',
    body: { status: 'Closed' },
  })
}

export function listSendRequestMatches(id: string): Promise<TripResponse[]> {
  return apiRequest<TripResponse[]>(`/api/v1/send-requests/${encodeURIComponent(id)}/matches`)
}

export function createContactEvent(body: CreateContactEventRequest): Promise<ContactEventResponse> {
  return apiRequest<ContactEventResponse>('/api/v1/contact-events', { method: 'POST', body })
}
