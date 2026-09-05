import { httpClient } from "@/shared/api/httpClient";
import type { Product } from "@/types/product";

type ProductDto = {
  id: string;
  name: string;
  description: string;
  category: string;
  price: number;
  rating: number;
};
type ProductCollectionDto = { items: ProductDto[]; total: number };
const accents: Record<string, string> = {
  Footwear: "from-emerald-100 to-teal-200",
  Bags: "from-orange-100 to-amber-200",
  Audio: "from-violet-100 to-indigo-200",
  Outdoors: "from-sky-100 to-cyan-200",
  Home: "from-rose-100 to-pink-200",
  Accessories: "from-stone-200 to-zinc-300",
};
const toProduct = (product: ProductDto): Product => ({
  ...product,
  accent: accents[product.category] ?? "from-slate-100 to-slate-200",
});

export async function getProducts(): Promise<Product[]> {
  const { data } = await httpClient.get<ProductCollectionDto>("/products");
  return data.items.map(toProduct);
}

export async function getProduct(id: string): Promise<Product | undefined> {
  const { data } = await httpClient.get<ProductDto>(`/products/${id}`);
  return toProduct(data);
}

export async function getProductQuote(id: string) { const { data } = await httpClient.get<{ variantId: string }>(`/products/${id}/quote`); return data; }
