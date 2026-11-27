// Cloudflare Workers entry. The React build is served by Cloudflare as static
// assets; only /api/* requests reach this Express app.
import { httpServerHandler } from 'cloudflare:node'
import { createApp } from './app.js'

createApp().listen(3000)

export default httpServerHandler({ port: 3000 })
