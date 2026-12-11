import type { Address, BillingPreference, PhoneNumber, ResidentDetail, ResidentInput } from './api'

// Form state for a resident and conversion to and from the API types.

export interface ResidentFormValue {
  firstName: string
  lastName: string
  email: string
  phoneNumbers: { number: string; label: string }[]
  address: { street: string; houseNumber: string; postalCode: string; city: string; country: string }
  preferredLanguage: string
  billingPreference: BillingPreference | ''
  remarks: string
}

export function emptyResident(): ResidentFormValue {
  return {
    firstName: '',
    lastName: '',
    email: '',
    phoneNumbers: [],
    address: { street: '', houseNumber: '', postalCode: '', city: '', country: '' },
    preferredLanguage: '',
    billingPreference: '',
    remarks: '',
  }
}

export function fromDetail(r: ResidentDetail): ResidentFormValue {
  const a: Address = r.address
  return {
    firstName: r.firstName,
    lastName: r.lastName,
    email: r.email ?? '',
    phoneNumbers: r.phoneNumbers.map((p: PhoneNumber) => ({ number: p.number, label: p.label ?? '' })),
    address: {
      street: a.street ?? '',
      houseNumber: a.houseNumber ?? '',
      postalCode: a.postalCode ?? '',
      city: a.city ?? '',
      country: a.country ?? '',
    },
    preferredLanguage: r.preferredLanguage ?? '',
    billingPreference: r.billingPreference ?? '',
    remarks: r.remarks ?? '',
  }
}

export function toInput(v: ResidentFormValue): ResidentInput {
  const blankToNull = (s: string) => (s.trim() === '' ? null : s)
  return {
    firstName: v.firstName,
    lastName: v.lastName,
    email: blankToNull(v.email),
    phoneNumbers: v.phoneNumbers
      .filter((p) => p.number.trim() !== '')
      .map((p) => ({ number: p.number, label: blankToNull(p.label) })),
    address: {
      street: blankToNull(v.address.street),
      houseNumber: blankToNull(v.address.houseNumber),
      postalCode: blankToNull(v.address.postalCode),
      city: blankToNull(v.address.city),
      country: blankToNull(v.address.country),
    },
    preferredLanguage: blankToNull(v.preferredLanguage),
    billingPreference: v.billingPreference === '' ? null : v.billingPreference,
    remarks: blankToNull(v.remarks),
  }
}
