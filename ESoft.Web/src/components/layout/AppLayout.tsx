import { Link, Outlet } from "@tanstack/react-router";
import { Menu, Search, ShoppingBag, UserRound, X } from "lucide-react";
import { useState } from "react";
import { useAppSelector } from "@/app/store/hooks";
import { selectCartCount } from "@/features/cart/selectors";

const nav = [
  { label: "Shop", to: "/products" },
  { label: "New arrivals", to: "/products" },
  { label: "Our story", to: "/about" },
  { label: "Wishlist", to: "/wishlist" },
];

export function AppLayout() {
  const [mobileOpen, setMobileOpen] = useState(false);
  const count = useAppSelector(selectCartCount);
  return (
    <div className="min-h-screen">
      <div className="bg-ink px-4 py-2 text-center text-xs font-medium tracking-wide text-white">
        Free shipping on orders over $75 · 30-day returns
      </div>
      <header className="sticky top-0 z-40 border-b border-black/5 bg-white/95 backdrop-blur">
        <div className="page-shell flex h-18 items-center justify-between gap-5">
          <button
            className="focus-ring rounded-lg p-2 md:hidden"
            onClick={() => setMobileOpen(!mobileOpen)}
            aria-label="Toggle menu"
          >
            {mobileOpen ? <X /> : <Menu />}
          </button>
          <Link
            to="/"
            className="focus-ring rounded text-2xl font-black tracking-tight text-ink"
          >
            esoft<span className="text-brand-500">.</span>
          </Link>
          <nav className="hidden items-center gap-8 md:flex">
            {nav.map((item) => (
              <Link
                key={item.label}
                to={item.to}
                className="focus-ring rounded text-sm font-semibold text-slate-600 transition hover:text-brand-600 [&.active]:text-brand-600"
              >
                {item.label}
              </Link>
            ))}
          </nav>
          <div className="flex items-center gap-1">
            <Link
              to="/products"
              aria-label="Search products"
              className="focus-ring rounded-full p-2.5 hover:bg-slate-100"
            >
              <Search size={20} />
            </Link>
            <Link
              to="/account"
              aria-label="Account"
              className="focus-ring hidden rounded-full p-2.5 hover:bg-slate-100 sm:block"
            >
              <UserRound size={20} />
            </Link>
            <Link
              to="/cart"
              aria-label={`Cart with ${count} items`}
              className="focus-ring relative rounded-full p-2.5 hover:bg-slate-100"
            >
              <ShoppingBag size={21} />
              {count > 0 && (
                <span className="absolute right-0 top-0 grid h-5 min-w-5 place-items-center rounded-full bg-brand-500 px-1 text-[10px] font-bold text-white">
                  {count}
                </span>
              )}
            </Link>
          </div>
        </div>
        {mobileOpen && (
          <nav className="border-t bg-white px-5 py-4 md:hidden">
            {nav.map((item) => (
              <Link
                key={item.label}
                to={item.to}
                onClick={() => setMobileOpen(false)}
                className="block rounded-lg px-3 py-3 font-semibold hover:bg-brand-50"
              >
                {item.label}
              </Link>
            ))}
          </nav>
        )}
      </header>
      <main>
        <Outlet />
      </main>
      <footer className="mt-20 border-t bg-white">
        <div className="page-shell grid gap-8 py-12 sm:grid-cols-3">
          <div>
            <div className="text-xl font-black">
              esoft<span className="text-brand-500">.</span>
            </div>
            <p className="mt-3 max-w-xs text-sm leading-6 text-slate-500">
              Everyday goods, chosen with care and delivered simply.
            </p>
          </div>
          <div>
            <h2 className="text-sm font-bold">Shop</h2>
            <Link
              to="/products"
              className="mt-3 block text-sm text-slate-500 hover:text-brand-600"
            >
              All products
            </Link>
          </div>
          <div>
            <h2 className="text-sm font-bold">Built for clarity</h2>
            <p className="mt-3 text-sm leading-6 text-slate-500">
              React + Redux Toolkit + TanStack Query and Router.
            </p>
          </div>
        </div>
      </footer>
    </div>
  );
}
