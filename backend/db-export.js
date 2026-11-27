// Saves the database into the `database/` folder as one JSON file per collection,
// so it can be committed and restored on another PC with `npm run db:import`.
//
//   npm run db:export
//
// User accounts are NOT exported: they contain password hashes, which do not
// belong in a git repository. On a fresh PC the first visit creates the owner account.
import { mkdirSync, writeFileSync } from 'node:fs'
import path from 'node:path'
import { fileURLToPath } from 'node:url'
import { MongoClient, BSON } from 'mongodb'

try {
  process.loadEnvFile()
} catch {
  // no .env file; rely on real environment variables
}

export const COLLECTIONS = ['stylists', 'services', 'products', 'clients', 'reservations', 'sales', 'counters']
export const DATA_DIR = path.join(path.dirname(fileURLToPath(import.meta.url)), '..', 'database')

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const client = await new MongoClient(process.env.MONGODB_URI, { serverSelectionTimeoutMS: 5000 }).connect()
  try {
    const db = client.db(process.env.DB_NAME || 'salon')
    mkdirSync(DATA_DIR, { recursive: true })
    for (const name of COLLECTIONS) {
      const docs = await db.collection(name).find().sort({ _id: 1 }).toArray()
      // Canonical EJSON keeps MongoDB ids as ids (not plain text) when imported again.
      writeFileSync(path.join(DATA_DIR, `${name}.json`), BSON.EJSON.stringify(docs, undefined, 2, { relaxed: false }) + '\n')
      console.log(`${name}: ${docs.length}`)
    }
    console.log(`Exported "${db.databaseName}" to the database/ folder.`)
  } finally {
    await client.close()
  }
}
