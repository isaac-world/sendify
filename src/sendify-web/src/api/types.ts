export type ApiErrorBody = {
  code: string
  message: string
}

export type ApiProblem = {
  type: string
  title: string
  status: number
  errors: ApiErrorBody[]
}

export type SendOtpResponse = {
  expiresAt: string
}

export type TokenResponse = {
  accessToken: string
  refreshToken: string
  expiresAt: string
  refreshTokenExpiresAt: string
  userId: string
  phoneLast4: string
}

export type TelegramAuthResponse = {
  linked: boolean
  accessToken: string | null
  refreshToken: string | null
  expiresAt: string | null
  refreshTokenExpiresAt: string | null
  userId: string | null
  phoneLast4: string | null
}

export type ParcelType = 'Documents' | 'Electronics' | 'Clothing' | 'Food' | 'Fragile'

export type ContactChannel = 'Sms' | 'Call' | 'WhatsApp' | 'Telegram' | 'Email'

export type TripStatus = 'Active' | 'Occupied' | 'Cancelled'

export type SendRequestStatus = 'Open' | 'Matched' | 'Closed'

export type PostTripBody = {
  fromCity: string | null
  fromCountry: string | null
  toCity: string | null
  toCountry: string | null
  travelDate: string | null
  acceptedParcelTypes: ParcelType[] | null
  maxWeightKg: number | null
  priceAmount: number | null
  priceCurrency: string | null
  priceNegotiable: boolean
  contactChannels: ContactChannel[] | null
  notes: string | null
  email: string | null
}

export type TripResponse = {
  id: string
  travelerId: string
  fromCity: string
  fromCountry: string
  toCity: string
  toCountry: string
  travelDate: string
  acceptedParcelTypes: ParcelType[]
  maxWeightKg: number
  priceAmount: number | null
  priceCurrency: string | null
  priceNegotiable: boolean
  contactChannels: ContactChannel[]
  notes: string | null
  status: TripStatus
  expiresAt: string
  travelerPhoneLast4: string
}

export type PostSendRequestBody = {
  fromCity: string | null
  fromCountry: string | null
  toCity: string | null
  toCountry: string | null
  deadline: string | null
  parcelType: string | null
  weightKg: number | null
  lengthCm: number | null
  widthCm: number | null
  heightCm: number | null
  notes: string | null
}

export type SendRequestResponse = {
  id: string
  senderId: string
  fromCity: string
  fromCountry: string
  toCity: string
  toCountry: string
  deadline: string
  parcelType: ParcelType
  weightKg: number
  lengthCm: number | null
  widthCm: number | null
  heightCm: number | null
  notes: string | null
  status: SendRequestStatus
}

export type CreateContactEventRequest = {
  tripId: string | null
  sendRequestId: string | null
  channel: string | null
}

export type ContactEventResponse = {
  id: string
  channel: string
  deeplink: string
}
