# Salon System

Reservations, stylists, services, product inventory, checkout and reports for a men's hair salon.
MERN stack: MongoDB, Express, React, Node.

## Run on this PC

Needs Node.js and a MongoDB (local, or a MongoDB Atlas connection string in `.env`).

```
npm install
npm run dev
```

Open http://localhost:4310. The first visit asks you to create the owner account.

### The database in this repo

The `database/` folder holds a copy of the data (one JSON file per collection). On a new PC, after `npm install`
and creating `.env`:

```
npm run db:import
```

This loads it into the MongoDB named in `.env`. It refuses if that database already has data;
`npm run db:import -- --force` replaces the data instead. To refresh the copy in the repo after changes, run
`npm run db:export` and commit the `database/` folder.

User accounts are not included (they hold password hashes), so the first visit on a new PC creates the owner account.

`npm run seed` fills an empty database with sample stylists, services, products, clients, reservations and sales.

The interface is in English and Arabic; the switch is in the header and on the login screen. Texts live in
`frontend/src/shared/i18n.ts`, and the Arabic versions of backend error messages in `backend/i18n.js`.

Settings live in `.env` (see `.env.example`). The salon name and currency symbol are in `frontend/src/shared/config.ts`.

`npm run typecheck` runs the strict TypeScript check on the frontend.

While developing, `npm run dev:api` and `npm run dev:web` (in two terminals) give live reload at http://localhost:5173.

## Deploy for free (Cloudflare + MongoDB Atlas)

Needs Node.js 22.12 or newer for Cloudflare's `wrangler` tool.

1. **Database:** create a free M0 cluster at mongodb.com/atlas. Add a database user, allow access from anywhere
   (`0.0.0.0/0`, because Cloudflare has no fixed IP addresses), and copy the connection string.
2. **Log in to Cloudflare:** `npx wrangler login`
3. **First deploy:** `npm run deploy`
4. **Secrets:**
   ```
   npx wrangler secret put MONGODB_URI      # the Atlas connection string
   npx wrangler secret put SESSION_SECRET   # any long random text
   ```
5. Open the `https://salon-system.<your-account>.workers.dev` address it prints and create the owner account
   straight away: until an owner exists, anyone who opens the address can create it.

To update later: `npm run deploy`.

The same code also runs on any normal Node host (`npm run build && npm start`).

## Layout

- `backend/app.js`: all API routes (Express)
- `backend/node.js`: entry for normal Node; `backend/worker.js`: entry for Cloudflare
- `frontend/src/shared/sharedservice.ts`: every endpoint the screens call, all going through the single `ClientProxy`
  function. Any backend error is shown by the `BA_ALERT` component.
- `frontend/src/shared`: also `types.ts` (data shapes), `config.ts` (salon name, currency) and `helpers.ts` (dates, money)
- `frontend/src/components`: reusable `BA_*` components (button, input, select, table, modal, alert...)
- `frontend/src/screens`: one file per screen
