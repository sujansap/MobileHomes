import { Link } from 'react-router'
import type { LotListItem } from '../api'
import { nl } from '../texts/nl'

const t = nl.lot

/** The lots as number plates, so empty ones stand out at a glance. */
export function LotTiles({ lots }: { lots: LotListItem[] }) {
  return (
    <ul className="tiles">
      {lots.map((lot) => {
        const empty = lot.status === 'Empty'
        return (
          <li key={lot.number}>
            <Link to={`/standplaatsen/${lot.number}`} className={`tile ${empty ? 'tile-empty' : ''}`}>
              <span className="tile-number">
                <span className="visually-hidden">{t.lot} </span>
                {lot.number}
              </span>
              <span className="tile-names">
                {empty ? t.empty : lot.residentNames.map((name, i) => <span key={i}>{name}</span>)}
              </span>
              {lot.groundTenure && (
                <span className="tile-tenure">
                  {lot.groundTenure === 'Unknown' ? t.tenureUnknown : nl.tenure[lot.groundTenure]}
                </span>
              )}
            </Link>
          </li>
        )
      })}
    </ul>
  )
}
