import type { TFunction } from 'i18next'

import type { ContactChannel, ParcelType, PostTripBody } from '../api/types.ts'
import { resolveCanonicalCity } from './cities.ts'

export const parcelTypes: readonly ParcelType[] = [
  'Documents',
  'Electronics',
  'Clothing',
  'Food',
  'Fragile',
]

export const contactChannels: readonly ContactChannel[] = [
  'Sms',
  'Call',
  'WhatsApp',
  'Telegram',
  'Email',
]

export const launchCountries = ['AZ', 'GE', 'KZ', 'PL', 'RU', 'TR', 'TM', 'UA', 'UZ'] as const

export type LaunchCountry = (typeof launchCountries)[number]

export const tripCurrencies = ['AZN', 'USD', 'EUR', 'RUB'] as const

export type TripCurrency = (typeof tripCurrencies)[number]

export const cityNameMaxLength = 120
export const notesMaxLength = 2000
export const emailMaxLength = 320

export type TripFormValues = {
  fromCity: string
  fromCountry: string
  toCity: string
  toCountry: string
  travelDate: string
  acceptedParcelTypes: ParcelType[]
  maxWeightKg: string
  priceNegotiable: boolean
  priceAmount: string
  priceCurrency: string
  contactChannels: ContactChannel[]
  email: string
  notes: string
}

export type TripFormField = keyof TripFormValues

export type TripFormErrors = Partial<Record<TripFormField, string>>

export const emptyTripForm = (): TripFormValues => ({
  fromCity: '',
  fromCountry: 'AZ',
  toCity: '',
  toCountry: 'AZ',
  travelDate: '',
  acceptedParcelTypes: [],
  maxWeightKg: '',
  priceNegotiable: false,
  priceAmount: '',
  priceCurrency: 'AZN',
  contactChannels: [],
  email: '',
  notes: '',
})

export function isLaunchCountry(value: string): value is LaunchCountry {
  return (launchCountries as readonly string[]).includes(value)
}

export function isTripCurrency(value: string): value is TripCurrency {
  return (tripCurrencies as readonly string[]).includes(value)
}

function parsePositiveNumber(value: string): number | null {
  const trimmed = value.trim()
  if (trimmed.length === 0) {
    return null
  }

  const parsed = Number(trimmed)
  if (!Number.isFinite(parsed)) {
    return null
  }

  return parsed
}

function hasAtMostTwoDecimals(value: number): boolean {
  return Math.round(value * 100) === value * 100
}

function isValidEmail(value: string): boolean {
  const trimmed = value.trim()
  if (trimmed.length === 0 || trimmed.length > emailMaxLength) {
    return false
  }

  return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(trimmed)
}

export function validateTripForm(
  values: TripFormValues,
  today: string,
  t: TFunction,
): TripFormErrors {
  const errors: TripFormErrors = {}
  const fromCity = values.fromCity.trim()
  const toCity = values.toCity.trim()

  if (fromCity.length === 0) {
    errors.fromCity = t('errors.trip.from_city_required')
  } else if (fromCity.length > cityNameMaxLength) {
    errors.fromCity = t('errors.city.too_long')
  }

  if (toCity.length === 0) {
    errors.toCity = t('errors.trip.to_city_required')
  } else if (toCity.length > cityNameMaxLength) {
    errors.toCity = t('errors.city.too_long')
  }

  if (!isLaunchCountry(values.fromCountry)) {
    errors.fromCountry = t('errors.trip.from_country_required')
  }

  if (!isLaunchCountry(values.toCountry)) {
    errors.toCountry = t('errors.trip.to_country_required')
  }

  if (values.travelDate.trim().length === 0) {
    errors.travelDate = t('errors.trip.travel_date_required')
  } else if (values.travelDate < today) {
    errors.travelDate = t('errors.trip.travel_date_in_past')
  }

  if (values.acceptedParcelTypes.length === 0) {
    errors.acceptedParcelTypes = t('errors.trip.parcel_types_required')
  }

  const weight = parsePositiveNumber(values.maxWeightKg)
  if (values.maxWeightKg.trim().length === 0) {
    errors.maxWeightKg = t('errors.trip.weight_required')
  } else if (weight === null || weight <= 0 || !hasAtMostTwoDecimals(weight)) {
    errors.maxWeightKg = t('errors.trip.weight_invalid')
  }

  if (!values.priceNegotiable) {
    const amount = parsePositiveNumber(values.priceAmount)
    if (values.priceAmount.trim().length === 0) {
      errors.priceAmount = t('errors.trip.price_required')
    } else if (amount === null || amount <= 0 || !hasAtMostTwoDecimals(amount)) {
      errors.priceAmount = t('errors.trip.price_invalid')
    }

    if (!isTripCurrency(values.priceCurrency)) {
      errors.priceCurrency = t('errors.trip.currency_unsupported')
    }
  }

  if (values.contactChannels.length === 0) {
    errors.contactChannels = t('errors.trip.contact_channels_required')
  }

  if (values.contactChannels.includes('Email')) {
    if (values.email.trim().length === 0) {
      errors.email = t('errors.trip.email_required')
    } else if (!isValidEmail(values.email)) {
      errors.email = t('errors.email.invalid')
    }
  }

  if (values.notes.trim().length > notesMaxLength) {
    errors.notes = t('errors.trip.notes_too_long')
  }

  return errors
}

export function toPostTripBody(values: TripFormValues): PostTripBody {
  const fromCity = resolveCanonicalCity(values.fromCity) ?? values.fromCity.trim()
  const toCity = resolveCanonicalCity(values.toCity) ?? values.toCity.trim()
  const notes = values.notes.trim()
  const emailSelected = values.contactChannels.includes('Email')

  return {
    fromCity,
    fromCountry: values.fromCountry,
    toCity,
    toCountry: values.toCountry,
    travelDate: values.travelDate,
    acceptedParcelTypes: values.acceptedParcelTypes,
    maxWeightKg: Number(values.maxWeightKg),
    priceAmount: values.priceNegotiable ? null : Number(values.priceAmount),
    priceCurrency: values.priceNegotiable ? null : values.priceCurrency,
    priceNegotiable: values.priceNegotiable,
    contactChannels: values.contactChannels,
    notes: notes.length > 0 ? notes : null,
    email: emailSelected ? values.email.trim() : null,
  }
}

export const tripErrorFields: Record<string, TripFormField> = {
  'trip.from_city_required': 'fromCity',
  'trip.to_city_required': 'toCity',
  'trip.from_country_required': 'fromCountry',
  'trip.to_country_required': 'toCountry',
  'trip.country_invalid': 'fromCountry',
  'trip.travel_date_required': 'travelDate',
  'trip.travel_date_in_past': 'travelDate',
  'trip.parcel_types_required': 'acceptedParcelTypes',
  'trip.parcel_type_invalid': 'acceptedParcelTypes',
  'trip.weight_required': 'maxWeightKg',
  'trip.weight_invalid': 'maxWeightKg',
  'trip.price_required': 'priceAmount',
  'trip.price_invalid': 'priceAmount',
  'trip.currency_unsupported': 'priceCurrency',
  'trip.contact_channels_required': 'contactChannels',
  'trip.contact_channel_invalid': 'contactChannels',
  'trip.email_required': 'email',
  'email.invalid': 'email',
  'trip.notes_too_long': 'notes',
}
