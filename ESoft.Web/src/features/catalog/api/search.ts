import axios from "axios";
import type { Product } from "@/types/product";

export type SearchParams = {
  q?: string;
  category?: string;
  brand?: string;
  minPrice?: number;
  maxPrice?: number;
  inStock?: boolean;
  sort?: "relevance" | "priceAscending" | "priceDescending" | "rating" | "newest";
  page?: number;
  pageSize?: number;
};

type SearchResponse = {
  items: Array<{
    productId: string;
    name: string;
    description: string;
    category: string;
    brand: string;
    price: number;
    rating: number;
    inStock: boolean;
  }>;
  total: number;
  page: number;
  pageSize: number;
};

export type ProductSearchPage = { items: Product[]; total: number; page: number; pageSize: number };

const accents: Record<string, string> = {
  Footwear: "from-emerald-100 to-teal-200",
  Bags: "from-orange-100 to-amber-200",
  Audio: "from-violet-100 to-indigo-200",
  Outdoors: "from-sky-100 to-cyan-200",
  Home: "from-rose-100 to-pink-200",
};

const apiBase = (import.meta.env.VITE_API_BASE_URL ?? "http://localhost:5100/api/v1")
  .replace(/\/api\/v1\/?$/, "");

export async function searchProducts(params: SearchParams): Promise<ProductSearchPage> {
  const { data } = await axios.get<SearchResponse>(`${apiBase}/api/v2/search/products`, {
    params: {
      query: params.q || undefined,
      category: params.category === "All" ? undefined : params.category,
      brand: params.brand || undefined,
      minimumPrice: params.minPrice,
      maximumPrice: params.maxPrice,
      inStock: params.inStock,
      sort: params.sort,
      page: params.page ?? 1,
      pageSize: params.pageSize ?? 24,
    },
  });

  return {
    total: data.total,
    page: data.page,
    pageSize: data.pageSize,
    items: data.items.map((item) => ({
      id: item.productId,
      name: item.name,
      description: item.description,
      category: item.category,
      price: item.price,
      rating: item.rating,
      badge: item.inStock ? undefined : "Out of stock",
      accent: accents[item.category] ?? "from-slate-100 to-slate-200",
    })),
  };
}
