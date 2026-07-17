import axios from 'axios'
import type { Product } from '@/types/product'

export const productsApi = axios.create({
  baseURL: import.meta.env.VITE_PRODUCTS_API_URL ?? 'http://localhost:5204',
  timeout: 5_000,
})

export const demoProducts: Product[] = [
  { id: 'air-knit', name: 'Air Knit Runner', category: 'Footwear', description: 'Breathable everyday trainers with responsive cushioning.', price: 89, rating: 4.8, badge: 'Best seller', accent: 'from-emerald-100 to-teal-200' },
  { id: 'city-pack', name: 'City Daypack', category: 'Bags', description: 'A compact, weather-ready pack for work and weekends.', price: 64, rating: 4.7, badge: 'New', accent: 'from-orange-100 to-amber-200' },
  { id: 'studio-headphones', name: 'Studio Wireless', category: 'Audio', description: 'Balanced sound and all-day comfort without the cables.', price: 129, rating: 4.9, accent: 'from-violet-100 to-indigo-200' },
  { id: 'trail-bottle', name: 'Trail Flask', category: 'Outdoors', description: 'Double-wall steel keeps drinks cold for up to 24 hours.', price: 32, rating: 4.6, accent: 'from-sky-100 to-cyan-200' },
  { id: 'soft-lamp', name: 'Soft Glow Lamp', category: 'Home', description: 'A warm, dimmable light designed for calm evenings.', price: 48, rating: 4.5, accent: 'from-rose-100 to-pink-200' },
  { id: 'daily-watch', name: 'Daily Watch', category: 'Accessories', description: 'A clean, durable timepiece for every kind of day.', price: 110, rating: 4.8, badge: 'Limited', accent: 'from-stone-200 to-zinc-300' },
]

export async function getProducts(): Promise<Product[]> {
  // The current Products service only exposes a weather sample. Keep the storefront
  // functional until a collection endpoint is implemented, then switch this to GET /products.
  await new Promise((resolve) => setTimeout(resolve, 350))
  return demoProducts
}

export async function getProduct(id: string): Promise<Product | undefined> {
  return (await getProducts()).find((product) => product.id === id)
}
