// Conversions between API timestamps (ISO, UTC) and the browser's local date inputs.

const pad = (n: number) => String(n).padStart(2, '0')

/** ISO timestamp → value for <input type="datetime-local"> in local time. */
export function toLocalInput(iso: string): string {
  const d = new Date(iso)
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`
}

/** <input type="datetime-local"> value (local time) → ISO timestamp. */
export function fromLocalInput(value: string): string {
  return new Date(value).toISOString()
}

/** Start of a local day ("YYYY-MM-DD") as ISO; `addDays` shifts it (1 = start of next day). */
export function startOfLocalDay(date: string, addDays = 0): string {
  const [y, m, d] = date.split('-').map(Number)
  return new Date(y, m - 1, d + addDays).toISOString()
}

export function nowLocalInput(): string {
  return toLocalInput(new Date().toISOString())
}
