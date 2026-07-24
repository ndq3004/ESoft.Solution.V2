import { useQuery } from "@tanstack/react-query";
import { useNavigate, useSearch } from "@tanstack/react-router";
import { Search } from "lucide-react";
import { productQueries } from "@/features/catalog/api/queries";
import { ProductCard } from "@/features/catalog/components/ProductCard";

export function ProductsPage() {
  const { q = "", category = "All" } = useSearch({ from: "/products" });
  const navigate = useNavigate({ from: "/products" });
  const { data = [], isPending } = useQuery(productQueries.all());
  const categories = ["All", ...new Set(data.map((p) => p.category))];
  const filtered = data.filter(
    (p) =>
      (category === "All" || p.category === category) &&
      p.name.toLowerCase().includes(q.toLowerCase()),
  );
  const update = (next: { q?: string; category?: string }) =>
    navigate({ search: (prev) => ({ ...prev, ...next }), replace: true });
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
          Six considered essentials. A real API can replace the demo source
          without changing these components.
        </p>
      </div>
      <div className="mt-9 flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex gap-2 overflow-x-auto pb-1">
          {categories.map((item) => (
            <button
              key={item}
              onClick={() => update({ category: item })}
              className={`focus-ring whitespace-nowrap rounded-full px-4 py-2 text-sm font-semibold ${category === item ? "bg-ink text-white" : "border bg-white text-slate-600 hover:border-brand-500"}`}
            >
              {item}
            </button>
          ))}
        </div>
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
            {filtered.length} products
          </div>
          <div className="mt-4 grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
            {filtered.map((product) => (
              <ProductCard key={product.id} product={product} />
            ))}
          </div>
          {filtered.length === 0 && (
            <div className="rounded-3xl border border-dashed py-20 text-center text-slate-500">
              No products match your search.
            </div>
          )}
        </>
      )}
    </section>
  );
}
