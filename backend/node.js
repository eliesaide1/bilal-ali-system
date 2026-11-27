// Normal Node.js entry: local development, or any Node host (Render, a VPS...).
import path from 'node:path'
import { fileURLToPath } from 'node:url'
import express from 'express'
import { createApp } from './app.js'

try {
  process.loadEnvFile()
} catch {
  // no .env file; rely on real environment variables
}

const dist = path.join(path.dirname(fileURLToPath(import.meta.url)), '..', 'frontend', 'dist')
const app = createApp()
app.use(express.static(dist))
app.use((req, res) => res.sendFile(path.join(dist, 'index.html')))

const port = Number(process.env.PORT) || 4310
app.listen(port, (err) => {
  if (err) {
    console.error(err.code === 'EADDRINUSE' ? `Port ${port} is already in use. Set a different PORT in .env.` : err)
    process.exit(1)
  }
  console.log(`Salon system running on http://localhost:${port}`)
})
