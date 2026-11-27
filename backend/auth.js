import { pbkdf2, randomBytes, createHmac, timingSafeEqual } from 'node:crypto'
import { promisify } from 'node:util'

const pbkdf2Async = promisify(pbkdf2)

export async function hashPassword(password) {
  const iterations = Number(process.env.PBKDF2_ITERATIONS) || 100000
  const salt = randomBytes(16).toString('hex')
  const hash = await pbkdf2Async(password, salt, iterations, 32, 'sha256')
  return `pbkdf2$${iterations}$${salt}$${hash.toString('hex')}`
}

export async function verifyPassword(password, stored) {
  const [scheme, iterations, salt, expected] = String(stored).split('$')
  if (scheme !== 'pbkdf2' || !expected) return false
  const hash = await pbkdf2Async(password, salt, Number(iterations), 32, 'sha256')
  const want = Buffer.from(expected, 'hex')
  return want.length === hash.length && timingSafeEqual(hash, want)
}

function secret() {
  const s = process.env.SESSION_SECRET
  if (!s || s.length < 16) throw new Error('SESSION_SECRET is not set (needs 16+ characters)')
  return s
}

const sign = (body) => createHmac('sha256', secret()).update(body).digest('base64url')

export function signToken(payload) {
  const body = Buffer.from(JSON.stringify(payload)).toString('base64url')
  return `${body}.${sign(body)}`
}

export function verifyToken(token) {
  const [body, sig] = String(token || '').split('.')
  if (!body || !sig) return null
  const want = Buffer.from(sign(body))
  const got = Buffer.from(sig)
  if (want.length !== got.length || !timingSafeEqual(want, got)) return null
  try {
    const payload = JSON.parse(Buffer.from(body, 'base64url').toString())
    return payload.exp > Date.now() ? payload : null
  } catch {
    return null
  }
}
