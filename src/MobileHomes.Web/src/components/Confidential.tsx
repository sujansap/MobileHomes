import { nl } from '../texts/nl'
import { Icon } from './Icon'

/** Lock in front of a confidential document type. */
export function Confidential() {
  return (
    <span className="confidential" title={nl.documents.confidential}>
      <Icon name="lock" />
      <span className="visually-hidden">{nl.documents.confidential}: </span>
    </span>
  )
}
