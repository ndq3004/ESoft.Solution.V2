# ESoft Web end-to-end tests

This standalone Playwright project exercises the `ESoft.Web` React storefront.
The tests mock the product API at the browser boundary, so the catalog and cart
scenarios do not require the backend services to be running.

## First-time setup

```powershell
cd tests/ESoft.Web.Playwright
npm install
npm run install:browsers
```

## Run

```powershell
npm test
```

Playwright starts the Vite development server automatically at
`http://127.0.0.1:4173`. To test an already-running deployment instead:

```powershell
$env:PLAYWRIGHT_BASE_URL = 'https://your-environment.example'
npm test
```

Use `npm run test:headed` to see the browser, `npm run test:ui` for Playwright's
interactive runner, and `npm run report` to reopen the latest HTML report.
