import type { Page } from '@playwright/test'

export const catalog = [
  {
    id: 'air-knit',
    name: 'Air Knit Runner',
    description: 'A light everyday runner with a breathable knit upper.',
    category: 'Footwear',
    price: 89,
    rating: 4.8,
  },
  {
    id: 'city-pack',
    name: 'City Daypack',
    description: 'A compact daypack for work and short trips.',
    category: 'Bags',
    price: 64,
    rating: 4.7,
  },
]

export async function mockCatalogApi(page: Page) {
  await page.route('**/api/v1/products', (route) =>
    route.fulfill({
      contentType: 'application/json',
      body: JSON.stringify({ items: catalog, total: catalog.length }),
    }),
  )

  await page.route('**/api/v1/products/*', (route) => {
    const id = new URL(route.request().url()).pathname.split('/').at(-1)
    const product = catalog.find((item) => item.id === id)

    return product
      ? route.fulfill({ contentType: 'application/json', body: JSON.stringify(product) })
      : route.fulfill({ status: 404, contentType: 'application/json', body: '{}' })
  })
}

