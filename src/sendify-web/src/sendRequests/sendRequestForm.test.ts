import { describe, expect, it } from 'vitest'

import i18n from '../i18n/index.ts'
import {
  emptySendRequestForm,
  toPostSendRequestBody,
  validateSendRequestForm,
} from './sendRequestForm.ts'

const today = '2026-12-28'

function filledForm() {
  return {
    ...emptySendRequestForm(),
    fromCity: 'Bakı',
    toCity: 'Gəncə',
    deadline: '2026-12-30',
    parcelType: 'Documents',
    weightKg: '2',
  }
}

describe('validateSendRequestForm', () => {
  it('requires the route, deadline, parcel type, and weight', () => {
    const errors = validateSendRequestForm(emptySendRequestForm(), today, i18n.t)
    expect(errors.fromCity).toBe('Enter an origin city.')
    expect(errors.toCity).toBe('Enter a destination city.')
    expect(errors.deadline).toBe('Enter a deadline.')
    expect(errors.parcelType).toBe('Choose a parcel type.')
    expect(errors.weightKg).toBe('Enter the parcel weight in kilograms.')
  })

  it('rejects a deadline in the past and a non-positive weight', () => {
    const errors = validateSendRequestForm(
      { ...filledForm(), deadline: '2026-12-01', weightKg: '0' },
      today,
      i18n.t,
    )
    expect(errors.deadline).toBe('The deadline cannot be in the past.')
    expect(errors.weightKg).toBe('The parcel weight must be greater than 0.')
  })

  it('requires every dimension when one side is entered', () => {
    const errors = validateSendRequestForm({ ...filledForm(), lengthCm: '10' }, today, i18n.t)
    expect(errors.lengthCm).toBe(
      'Enter length, width, and height greater than 0, or leave all three blank.',
    )
  })

  it('accepts a complete form with optional dimensions left blank', () => {
    expect(validateSendRequestForm(filledForm(), today, i18n.t)).toEqual({})
  })
})

describe('toPostSendRequestBody', () => {
  it('resolves city aliases and sends null dimensions and notes when they are empty', () => {
    expect(
      toPostSendRequestBody({
        ...filledForm(),
        fromCity: 'Baku',
        toCity: 'Ganja',
      }),
    ).toEqual({
      fromCity: 'Bakı',
      fromCountry: 'AZ',
      toCity: 'Gəncə',
      toCountry: 'AZ',
      deadline: '2026-12-30',
      parcelType: 'Documents',
      weightKg: 2,
      lengthCm: null,
      widthCm: null,
      heightCm: null,
      notes: null,
    })
  })

  it('includes dimensions and trimmed notes when they are present', () => {
    expect(
      toPostSendRequestBody({
        ...filledForm(),
        lengthCm: '20',
        widthCm: '10.5',
        heightCm: '4',
        notes: '  Handle with care  ',
      }),
    ).toEqual(
      expect.objectContaining({
        lengthCm: 20,
        widthCm: 10.5,
        heightCm: 4,
        notes: 'Handle with care',
      }),
    )
  })
})
