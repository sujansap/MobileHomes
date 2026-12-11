import type { BillingPreference } from '../api'
import type { ResidentFormValue } from '../residentForm'
import { nl } from '../texts/nl'

const t = nl.resident

/** Resident fields. `compact` shows only name, email and phone (used when registering occupants). */
export function ResidentFields({
  value,
  onChange,
  compact = false,
}: {
  value: ResidentFormValue
  onChange: (value: ResidentFormValue) => void
  compact?: boolean
}) {
  const set = <K extends keyof ResidentFormValue>(key: K, v: ResidentFormValue[K]) => onChange({ ...value, [key]: v })
  const setAddress = (key: keyof ResidentFormValue['address'], v: string) =>
    set('address', { ...value.address, [key]: v })
  const setPhone = (i: number, key: 'number' | 'label', v: string) =>
    set(
      'phoneNumbers',
      value.phoneNumbers.map((p, j) => (j === i ? { ...p, [key]: v } : p)),
    )
  const phones = compact && value.phoneNumbers.length === 0 ? [{ number: '', label: '' }] : value.phoneNumbers

  return (
    <div className="fields">
      <div className="row">
        <label>
          {t.firstName} *
          <input required value={value.firstName} onChange={(e) => set('firstName', e.target.value)} />
        </label>
        <label>
          {t.lastName} *
          <input required value={value.lastName} onChange={(e) => set('lastName', e.target.value)} />
        </label>
      </div>
      <label>
        {t.email}
        <input type="email" value={value.email} onChange={(e) => set('email', e.target.value)} />
      </label>

      <fieldset>
        <legend>{t.phones}</legend>
        {phones.map((p, i) => (
          <div className="row" key={i}>
            <label>
              {t.phoneNumber}
              <input
                type="tel"
                value={p.number}
                onChange={(e) =>
                  value.phoneNumbers.length === 0
                    ? set('phoneNumbers', [{ number: e.target.value, label: '' }])
                    : setPhone(i, 'number', e.target.value)
                }
              />
            </label>
            <label>
              {t.phoneLabel}
              <input
                value={p.label}
                onChange={(e) =>
                  value.phoneNumbers.length === 0
                    ? set('phoneNumbers', [{ number: '', label: e.target.value }])
                    : setPhone(i, 'label', e.target.value)
                }
              />
            </label>
            {!compact && (
              <button
                type="button"
                className="link"
                onClick={() => set('phoneNumbers', value.phoneNumbers.filter((_, j) => j !== i))}
              >
                {nl.app.delete}
              </button>
            )}
          </div>
        ))}
        {!compact && (
          <button
            type="button"
            className="link"
            onClick={() => set('phoneNumbers', [...value.phoneNumbers, { number: '', label: '' }])}
          >
            + {t.addPhone}
          </button>
        )}
      </fieldset>

      {!compact && (
        <>
          <fieldset>
            <legend>{t.address}</legend>
            <div className="row">
              <label className="grow">
                {t.street}
                <input value={value.address.street} onChange={(e) => setAddress('street', e.target.value)} />
              </label>
              <label className="small">
                {t.houseNumber}
                <input value={value.address.houseNumber} onChange={(e) => setAddress('houseNumber', e.target.value)} />
              </label>
            </div>
            <div className="row">
              <label className="small">
                {t.postalCode}
                <input value={value.address.postalCode} onChange={(e) => setAddress('postalCode', e.target.value)} />
              </label>
              <label className="grow">
                {t.city}
                <input value={value.address.city} onChange={(e) => setAddress('city', e.target.value)} />
              </label>
            </div>
            <label>
              {t.country}
              <input value={value.address.country} onChange={(e) => setAddress('country', e.target.value)} />
            </label>
          </fieldset>

          <div className="row">
            <label>
              {t.language}
              <input
                list="languages"
                value={value.preferredLanguage}
                onChange={(e) => set('preferredLanguage', e.target.value)}
              />
              <datalist id="languages">
                <option value="Nederlands" />
                <option value="Engels" />
                <option value="Duits" />
                <option value="Frans" />
              </datalist>
            </label>
            <label>
              {t.billing}
              <select
                value={value.billingPreference}
                onChange={(e) => set('billingPreference', e.target.value as BillingPreference | '')}
              >
                <option value="">{nl.app.none}</option>
                <option value="Online">{nl.billing.Online}</option>
                <option value="Post">{nl.billing.Post}</option>
              </select>
            </label>
          </div>

          <label>
            {t.remarks}
            <textarea
              rows={4}
              maxLength={4000}
              value={value.remarks}
              onChange={(e) => set('remarks', e.target.value)}
            />
          </label>
        </>
      )}
    </div>
  )
}
