import { MongoClient } from 'mongodb'

// Cloudflare Workers cannot reuse a connection across requests, so there we
// open one per request. On normal Node we share a single pooled client.
const isWorker = typeof navigator !== 'undefined' && navigator.userAgent === 'Cloudflare-Workers'
let shared

function config() {
  const uri = process.env.MONGODB_URI
  if (!uri) throw new Error('MONGODB_URI is not set')
  return { uri, dbName: process.env.DB_NAME || 'salon' }
}

export function dbMiddleware(req, res, next) {
  let client
  let connecting
  req.db = async () => {
    const { uri, dbName } = config()
    if (!isWorker) {
      shared ??= new MongoClient(uri, { serverSelectionTimeoutMS: 5000 }).connect()
      try {
        return (await shared).db(dbName)
      } catch (err) {
        shared = undefined
        throw err
      }
    }
    if (!connecting) {
      client = new MongoClient(uri, { maxPoolSize: 1, minPoolSize: 0, serverSelectionTimeoutMS: 5000 })
      connecting = client.connect()
    }
    return (await connecting).db(dbName)
  }
  res.on('close', () => {
    if (client) client.close().catch(() => {})
  })
  next()
}
