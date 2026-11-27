// Loads the JSON files from the `database/` folder into MongoDB.
//
//   npm run db:import              loads the data (refuses if the database already has data)
//   npm run db:import -- --force   REPLACES the existing data in those collections
//
// User accounts are never touched.
import { existsSync, readFileSync } from 'node:fs'
import path from 'node:path'
import { MongoClient, BSON } from 'mongodb'
import { COLLECTIONS, DATA_DIR } from './db-export.js'

try {
  process.loadEnvFile()
} catch {
  // no .env file; rely on real environment variables
}

const force = process.argv.includes('--force')
const client = await new MongoClient(process.env.MONGODB_URI, { serverSelectionTimeoutMS: 5000 }).connect()
let exitCode = 0
try {
  const db = client.db(process.env.DB_NAME || 'salon')

  const existing = {}
  for (const name of COLLECTIONS) existing[name] = await db.collection(name).countDocuments()
  if (Object.values(existing).some((n) => n > 0) && !force) {
    console.log(`The "${db.databaseName}" database already has data, so nothing was imported:`, existing)
    console.log('Run "npm run db:import -- --force" to replace it with the files in database/.')
    exitCode = 1
  } else {
    for (const name of COLLECTIONS) {
      const file = path.join(DATA_DIR, `${name}.json`)
      if (!existsSync(file)) {
        console.log(`${name}: no file, skipped`)
        continue
      }
      const docs = BSON.EJSON.parse(readFileSync(file, 'utf8'), { relaxed: false })
      await db.collection(name).deleteMany({})
      if (docs.length) await db.collection(name).insertMany(docs)
      console.log(`${name}: ${docs.length}`)
    }
    console.log(`Imported the database/ folder into "${db.databaseName}".`)
  }
} finally {
  await client.close()
}
process.exit(exitCode)
