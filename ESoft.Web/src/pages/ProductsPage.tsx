import { useQuery } from "@tanstack/react-query";
import { useNavigate, useSearch } from "@tanstack/react-router";
import { Search } from "lucide-react";
import { productQueries } from "@/features/catalog/api/queries";
import { ProductCard } from "@/features/catalog/components/ProductCard";

export function ProductsPage() {
  const { q = "", category = "All", brand = "", minPrice, maxPrice, inStock, sort = "relevance", page = 1 } = useSearch({ from: "/products" });
  const navigate = useNavigate({ from: "/products" });
  const { data, isPending, isError } = useQuery(productQueries.search({ q, category, brand, minPrice, maxPrice, inStock, sort, page }));
  const products = data?.items ?? [];
  const update = (next: { q?: string; category?: string; brand?: string; minPrice?: number; maxPrice?: number; inStock?: boolean; sort?: typeof sort; page?: number }) =>
    navigate({ search: (prev) => ({ ...prev, ...next, page: next.page ?? 1 }), replace: true });
  return (
    <section className="page-shell py-10">
      <div className="max-w-2xl">
        <p className="text-sm font-bold uppercase tracking-widest text-brand-600">
          The collection
        </p>
        <h1 className="mt-2 text-4xl font-black tracking-tight sm:text-5xl">
          Find your next favorite.
        </h1>
        <p className="mt-4 leading-7 text-slate-500">
          Search the catalog by keyword and refine the results.
        </p>
      </div>
      <div className="mt-9 flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex gap-2 overflow-x-auto pb-1">
          {["All", "Outdoors", "Footwear", "Bags", "Audio", "Home"].map((item) => (
            <button
              key={item}
              onClick={() => update({ category: item })}
              className={`focus-ring whitespace-nowrap rounded-full px-4 py-2 text-sm font-semibold ${category === item ? "bg-ink text-white" : "border bg-white text-slate-600 hover:border-brand-500"}`}
            >
              {item}
          </button>
          ))}
        </div>
        <select value={sort} onChange={(e) => update({ sort: e.target.value as typeof sort })} className="focus-ring rounded-full border bg-white px-4 py-2.5 text-sm">
          <option value="relevance">Relevance</option>
          <option value="priceAscending">Price: low to high</option>
          <option value="priceDescending">Price: high to low</option>
          <option value="rating">Rating</option>
          <option value="newest">Newest</option>
        </select>
        <label className="relative block sm:w-72">
          <Search
            className="absolute left-3 top-1/2 -translate-y-1/2 text-slate-400"
            size={18}
          />
          <input
            value={q}
            onChange={(e) => update({ q: e.target.value })}
            placeholder="Search products"
            className="focus-ring w-full rounded-full border bg-white py-2.5 pl-10 pr-4 text-sm"
          />
        </label>
      </div>
      <div className="mt-4 grid gap-3 sm:grid-cols-4">
        <input value={brand} onChange={(e) => update({ brand: e.target.value })} placeholder="Brand" className="focus-ring rounded-xl border bg-white px-3 py-2 text-sm" />
        <input type="number" value={minPrice ?? ""} onChange={(e) => update({ minPrice: e.target.value ? Number(e.target.value) : undefined })} placeholder="Min price" className="focus-ring rounded-xl border bg-white px-3 py-2 text-sm" />
        <input type="number" value={maxPrice ?? ""} onChange={(e) => update({ maxPrice: e.target.value ? Number(e.target.value) : undefined })} placeholder="Max price" className="focus-ring rounded-xl border bg-white px-3 py-2 text-sm" />
        <label className="flex items-center gap-2 rounded-xl border bg-white px-3 py-2 text-sm"><input type="checkbox" checked={inStock ?? false} onChange={(e) => update({ inStock: e.target.checked || undefined })} /> In stock only</label>
      </div>
      {isPending ? (
        <div className="grid gap-5 pt-8 sm:grid-cols-2 lg:grid-cols-3">
          {[1, 2, 3].map((i) => (
            <div
              key={i}
              className="aspect-[4/3] animate-pulse rounded-3xl bg-slate-200"
            />
          ))}
        </div>
      ) : (
        <>
          <div className="mt-5 text-sm text-slate-500">
            {data?.total ?? 0} products
          </div>
          <div className="mt-4 grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
            {products.map((product) => (
              <ProductCard key={product.id} product={product} />
            ))}
          </div>
          {products.length === 0 && !isError && (
            <div className="rounded-3xl border border-dashed py-20 text-center text-slate-500">
              No products match your search.
            </div>
          )}
          {isError && <div className="rounded-3xl border border-red-200 bg-red-50 py-8 text-center text-red-700">Search is temporarily unavailable. Please try again.</div>}
          {data && data.total > data.pageSize && (
            <div className="mt-8 flex items-center justify-center gap-3">
              <button disabled={page <= 1} onClick={() => update({ page: page - 1 })} className="focus-ring rounded-full border px-4 py-2 disabled:cursor-not-allowed disabled:opacity-50">Previous</button>
              <span className="text-sm text-slate-500">Page {data.page}</span>
              <button disabled={page * data.pageSize >= data.total} onClick={() => update({ page: page + 1 })} className="focus-ring rounded-full border px-4 py-2 disabled:cursor-not-allowed disabled:opacity-50">Next</button>
            </div>
          )}
        </>
      )}
    </section>
  );
}
