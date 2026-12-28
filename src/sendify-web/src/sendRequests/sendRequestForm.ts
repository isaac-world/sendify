import type { TFunction } from 'i18next'

import type { ParcelType, PostSendRequestBody } from '../api/types.ts'
import { resolveCanonicalCity } from '../trips/cities.ts'
import {
  cityNameMaxLength,
  isLaunchCountry,
  notesMaxLength,
  parcelTypes,
} from '../trips/tripForm.ts'

export type SendRequestFormValues = {
  fromCity: string
  fromCountry: string
  toCity: string
  toCountry: string
  deadline: string
  parcelType: string
  weightKg: string
  lengthCm: string
  widthCm: string
  heightCm: string
  notes: string
}

export type SendRequestFormField = keyof SendRequestFormValues

export type SendRequestFormErrors = Partial<Record<SendRequestFormField, string>>

export const emptySendRequestForm = (): SendRequestFormValues => ({
  fromCity: '',
  fromCountry: 'AZ',
  toCity: '',
  toCountry: 'AZ',
  deadline: '',
  parcelType: '',
  weightKg: '',
  lengthCm: '',
  widthCm: '',
  heightCm: '',
  notes: '',
})

export function isParcelType(value: string): value is ParcelType {
  return (parcelTypes as readonly string[]).includes(value)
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

function isValidPositiveMeasure(value: string): boolean {
  const parsed = parsePositiveNumber(value)
  return parsed !== null && parsed > 0 && hasAtMostTwoDecimals(parsed)
}

function optionalMeasure(value: string): number | null {
  const trimmed = value.trim()
  if (trimmed.length === 0) {
    return null
  }

  return Number(trimmed)
}

export function validateSendRequestForm(
  values: SendRequestFormValues,
  today: string,
  t: TFunction,
): SendRequestFormErrors {
  const errors: SendRequestFormErrors = {}
  const fromCity = values.fromCity.trim()
  const toCity = values.toCity.trim()

  if (fromCity.length === 0) {
    errors.fromCity = t('errors.send_request.from_city_required')
  } else if (fromCity.length > cityNameMaxLength) {
    errors.fromCity = t('errors.city.too_long')
  }

  if (toCity.length === 0) {
    errors.toCity = t('errors.send_request.to_city_required')
  } else if (toCity.length > cityNameMaxLength) {
    errors.toCity = t('errors.city.too_long')
  }

  if (!isLaunchCountry(values.fromCountry)) {
    errors.fromCountry = t('errors.send_request.from_country_required')
  }

  if (!isLaunchCountry(values.toCountry)) {
    errors.toCountry = t('errors.send_request.to_country_required')
  }

  if (values.deadline.trim().length === 0) {
    errors.deadline = t('errors.send_request.deadline_required')
  } else if (values.deadline < today) {
    errors.deadline = t('errors.send_request.deadline_in_past')
  }

  if (values.parcelType.trim().length === 0) {
    errors.parcelType = t('errors.send_request.parcel_type_required')
  } else if (!isParcelType(values.parcelType)) {
    errors.parcelType = t('errors.send_request.parcel_type_invalid')
  }

  const weight = parsePositiveNumber(values.weightKg)
  if (values.weightKg.trim().length === 0) {
    errors.weightKg = t('errors.send_request.weight_required')
  } else if (weight === null || weight <= 0 || !hasAtMostTwoDecimals(weight)) {
    errors.weightKg = t('errors.send_request.weight_invalid')
  }

  const dimensionValues = [values.lengthCm, values.widthCm, values.heightCm]
  const anyDimension = dimensionValues.some((value) => value.trim().length > 0)
  if (anyDimension && !dimensionValues.every((value) => isValidPositiveMeasure(value))) {
    const message = t('errors.send_request.dimensions_invalid')
    errors.lengthCm = message
    errors.widthCm = message
    errors.heightCm = message
  }

  if (values.notes.trim().length > notesMaxLength) {
    errors.notes = t('errors.send_request.notes_too_long')
  }

  return errors
}

export function toPostSendRequestBody(values: SendRequestFormValues): PostSendRequestBody {
  const fromCity = resolveCanonicalCity(values.fromCity) ?? values.fromCity.trim()
  const toCity = resolveCanonicalCity(values.toCity) ?? values.toCity.trim()
  const notes = values.notes.trim()

  return {
    fromCity,
    fromCountry: values.fromCountry,
    toCity,
    toCountry: values.toCountry,
    deadline: values.deadline,
    parcelType: values.parcelType,
    weightKg: Number(values.weightKg),
    lengthCm: optionalMeasure(values.lengthCm),
    widthCm: optionalMeasure(values.widthCm),
    heightCm: optionalMeasure(values.heightCm),
    notes: notes.length > 0 ? notes : null,
  }
}

export const sendRequestErrorFields: Record<string, SendRequestFormField> = {
  'send_request.from_city_required': 'fromCity',
  'send_request.to_city_required': 'toCity',
  'send_request.from_country_required': 'fromCountry',
  'send_request.to_country_required': 'toCountry',
  'send_request.country_invalid': 'fromCountry',
  'send_request.deadline_required': 'deadline',
  'send_request.deadline_in_past': 'deadline',
  'send_request.parcel_type_required': 'parcelType',
  'send_request.parcel_type_invalid': 'parcelType',
  'send_request.weight_required': 'weightKg',
  'send_request.weight_invalid': 'weightKg',
  'send_request.dimensions_invalid': 'lengthCm',
  'send_request.notes_too_long': 'notes',
  'city.too_long': 'fromCity',
}
