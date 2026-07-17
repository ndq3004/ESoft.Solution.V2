# ESoft Web

React storefront skeleton for the ESoft e-commerce services.

## State ownership

- **TanStack Query**: remote product, inventory, order, and customer data.
- **Redux Toolkit**: shared client state. The cart is persisted to `localStorage` under `esoft-cart`.
- **TanStack Router**: navigation and shareable product search/category parameters.
- **React state**: temporary component UI such as the mobile navigation.
- **React Hook Form + Zod**: checkout form state and validation.

This boundary avoids copying API cache data into Redux.

## Run locally

```powershell
Copy-Item .env.example .env
npm install
npm run dev
```

The storefront uses demo catalog data because the current Products API only contains the generated weather endpoint. Replace `getProducts` in `src/features/catalog/api/products.ts` when a collection endpoint is available.

## Inspect state in the browser

- React state: React Developer Tools → Components.
- Redux cart: Redux DevTools → Redux.
- TanStack Query cache: click the floating TanStack flower in development.
- Persisted cart: DevTools → Application → Local Storage → `esoft-cart`.
- Search/filter state: the `q` and `category` values in the address bar.

## Scripts

- `npm run dev` — start Vite.
- `npm run build` — type-check and create a production bundle.
- `npm run lint` — run the linter.
- `npm test` — run unit tests once.
