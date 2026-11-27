import { CURRENCY } from './config'

const pad = (n: number) => String(n).padStart(2, '0')
export const dateStr = (d: Date) => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`
export const timeStr = (d: Date) => `${pad(d.getHours())}:${pad(d.getMinutes())}`
export const today = () => dateStr(new Date())
export const nowLocal = () => `${today()} ${timeStr(new Date())}`

export function addDays(date: string, n: number) {
  const d = new Date(date + 'T12:00:00')
  d.setDate(d.getDate() + n)
  return dateStr(d)
}

export function nextHalfHour() {
  const d = new Date()
  d.setMinutes(d.getMinutes() < 30 ? 30 : 60, 0, 0)
  return timeStr(d)
}

// Amounts are stored as whole cents.
// The invisible direction marks around the amount keep the currency symbol and
// the digits in the same order inside Arabic (right-to-left) text.
export const money = (cents: number) => '⁦' + CURRENCY + ((cents || 0) / 100).toFixed(2) + '⁩'
export const toCents = (text: string) => Math.round(parseFloat(text || '0') * 100)
