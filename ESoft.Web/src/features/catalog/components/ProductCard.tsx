import { Link } from "@tanstack/react-router";
import { Plus, Star } from "lucide-react";
import { useAppDispatch } from "@/app/store/hooks";
import { replaceCart } from "@/features/cart/cartSlice";
import { setCartItem } from "@/features/cart/cartApi";
import type { Product } from "@/types/product";

export function ProductCard({ product }: { product: Product }) {
  const dispatch = useAppDispatch();
  return (
    <article className="group overflow-hidden rounded-3xl border border-black/5 bg-white shadow-sm transition hover:-translate-y-1 hover:shadow-xl hover:shadow-slate-200/60">
      <Link
        to="/products/$productId"
        params={{ productId: product.id }}
        className={`relative grid aspect-[4/3] place-items-center bg-gradient-to-br ${product.accent}`}
      >
        {product.badge && (
          <span className="absolute left-4 top-4 rounded-full bg-white/90 px-3 py-1 text-xs font-bold shadow-sm">
            {product.badge}
          </span>
        )}
        <span aria-hidden className="text-7xl drop-shadow-sm">
          {product.category === "Footwear"
            ? "👟"
            : product.category === "Bags"
              ? "🎒"
              : product.category === "Audio"
                ? "🎧"
                : product.category === "Outdoors"
                  ? "🥤"
                  : product.category === "Home"
                    ? "💡"
                    : "⌚"}
        </span>
      </Link>
      <div className="p-5">
        <div className="text-xs font-semibold uppercase tracking-widest text-slate-400">
          {product.category}
        </div>
        <Link
          to="/products/$productId"
          params={{ productId: product.id }}
          className="mt-1 block text-lg font-bold hover:text-brand-600"
        >
          {product.name}
        </Link>
        <div className="mt-4 flex items-center justify-between">
          <div>
            <div className="font-bold">${product.price.toFixed(2)}</div>
            <div className="mt-1 flex items-center gap-1 text-xs text-slate-500">
              <Star size={13} className="fill-amber-400 text-amber-400" />
              {product.rating}
            </div>
          </div>
          <button
            onClick={async () => dispatch(replaceCart(await setCartItem(product.id, 1)))}
            className="focus-ring grid h-11 w-11 place-items-center rounded-full bg-ink text-white transition hover:bg-brand-600"
            aria-label={`Add ${product.name} to cart`}
          >
            <Plus />
          </button>
        </div>
      </div>
    </article>
  );
}
