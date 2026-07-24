import { Link } from "@tanstack/react-router";
import { ArrowRight, Leaf, PackageCheck, ShieldCheck } from "lucide-react";
import { useQuery } from "@tanstack/react-query";
import { ProductCard } from "@/features/catalog/components/ProductCard";
import { productQueries } from "@/features/catalog/api/queries";

export function HomePage() {
  const { data = [] } = useQuery(productQueries.all());
  return (
    <>
      <section className="page-shell py-8 sm:py-12">
        <div className="relative overflow-hidden rounded-[2rem] bg-ink px-6 py-14 text-white sm:px-12 sm:py-20 lg:px-20">
          <div className="absolute -right-24 -top-32 h-96 w-96 rounded-full bg-brand-500/30 blur-3xl" />
          <div className="absolute bottom-0 right-12 hidden text-[11rem] opacity-90 lg:block">
            👟
          </div>
          <div className="relative max-w-2xl">
            <span className="rounded-full bg-white/10 px-3 py-1 text-xs font-bold uppercase tracking-widest text-brand-100">
              The everyday edit
            </span>
            <h1 className="mt-6 text-4xl font-black leading-[1.05] tracking-tight sm:text-6xl">
              Better essentials.
              <br />
              <span className="text-brand-100">Less searching.</span>
            </h1>
            <p className="mt-6 max-w-lg text-base leading-7 text-slate-300 sm:text-lg">
              Useful, well-made products selected to make the everyday feel a
              little easier.
            </p>
            <Link
              to="/products"
              className="focus-ring mt-8 inline-flex items-center gap-2 rounded-full bg-brand-500 px-6 py-3.5 font-bold text-white transition hover:bg-brand-600"
            >
              Shop collection <ArrowRight size={18} />
            </Link>
          </div>
        </div>
      </section>
      <section className="page-shell py-12">
        <div className="flex items-end justify-between gap-4">
          <div>
            <p className="text-sm font-bold uppercase tracking-widest text-brand-600">
              Popular now
            </p>
            <h2 className="mt-2 text-3xl font-black tracking-tight">
              Customer favorites
            </h2>
          </div>
          <Link
            to="/products"
            className="hidden items-center gap-1 text-sm font-bold text-brand-600 sm:flex"
          >
            View all <ArrowRight size={16} />
          </Link>
        </div>
        <div className="mt-7 grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
          {data.slice(0, 3).map((product) => (
            <ProductCard key={product.id} product={product} />
          ))}
        </div>
      </section>
      <section className="page-shell py-10">
        <div className="grid gap-4 rounded-3xl border bg-white p-6 sm:grid-cols-3 sm:p-8">
          {[
            [PackageCheck, "Free delivery", "On orders over $75"],
            [ShieldCheck, "Easy returns", "30 days, no stress"],
            [Leaf, "Thoughtful picks", "Quality over clutter"],
          ].map(([Icon, title, copy]) => (
            <div key={title as string} className="flex items-center gap-4 p-3">
              <span className="grid h-11 w-11 shrink-0 place-items-center rounded-2xl bg-brand-50 text-brand-600">
                <Icon size={21} />
              </span>
              <div>
                <h3 className="font-bold">{title as string}</h3>
                <p className="text-sm text-slate-500">{copy as string}</p>
              </div>
            </div>
          ))}
        </div>
      </section>
    </>
  );
}
