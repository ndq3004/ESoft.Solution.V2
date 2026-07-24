import { expect, test } from '@playwright/test'
import { mockCatalogApi } from './fixtures/catalog'

test.beforeEach(async ({ page }) => {
  await mockCatalogApi(page)
  await page.goto('/')
})

test('opens the catalog and filters products', async ({ page }) => {
  await page.getByRole('link', { name: 'Shop collection' }).click()

  await expect(page).toHaveURL(/\/products$/)
  await expect(page.getByRole('heading', { name: 'Find your next favorite.' })).toBeVisible()
  await expect(page.getByText('2 products')).toBeVisible()

  await page.getByPlaceholder('Search products').fill('daypack')

  await expect(page).toHaveURL(/q=daypack/)
  await expect(page.getByRole('link', { name: 'City Daypack' })).toBeVisible()
  await expect(page.getByRole('link', { name: 'Air Knit Runner' })).toHaveCount(0)
})

test('adds a product to the cart and updates its quantity', async ({ page }) => {
  await page.goto('/products')
  await page.getByRole('button', { name: 'Add Air Knit Runner to cart' }).click()
  await page.getByRole('link', { name: 'Cart with 1 items' }).click()

  await expect(page.getByRole('heading', { name: 'Your cart' })).toBeVisible()
  await expect(page.getByRole('heading', { name: 'Air Knit Runner' })).toBeVisible()
  await expect(page.getByText('$89.00 each')).toBeVisible()

  await page.getByRole('button', { name: 'Increase quantity' }).click()

  await expect(page.getByRole('link', { name: 'Cart with 2 items' })).toBeVisible()
  await expect(page.getByRole('article').getByText('$178.00', { exact: true })).toBeVisible()
  await expect(page.getByRole('complementary').getByText('$178.00', { exact: true })).toHaveCount(2)
})

test('shows validation errors during checkout', async ({ page }) => {
  await page.goto('/products')
  await page.getByRole('button', { name: 'Add Air Knit Runner to cart' }).click()
  await page.goto('/checkout')
  await page.getByRole('button', { name: 'Validate and continue' }).click()

  await expect(page.getByText('Enter a valid email address')).toBeVisible()
  await expect(page.getByText('Enter your full name')).toBeVisible()
  await expect(page.getByText('Enter a complete shipping address')).toBeVisible()
})
