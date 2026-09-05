import { Link, useParams } from "@tanstack/react-router";
import { useQuery } from "@tanstack/react-query";
import { useState } from "react";
import { ArrowLeft, Check, Heart, ShoppingBag, Star } from "lucide-react";
import { productQueries } from "@/features/catalog/api/queries";
import { getProductQuote } from "@/features/catalog/api/products";
import { saveProduct } from "@/features/wishlist/wishlistApi";
import { useAppDispatch } from "@/app/store/hooks";
import { replaceCart } from "@/features/cart/cartSlice";
import { setCartItem } from "@/features/cart/cartApi";

export function ProductDetailPage() {
  const { productId } = useParams({ from: "/products/$productId" });
  const dispatch = useAppDispatch();
  const [saving, setSaving] = useState(false);
  const [saved, setSaved] = useState(false);
  const { data: product, isPending } = useQuery(
    productQueries.detail(productId),
  );
  if (isPending)
    return <div className="page-shell py-20 text-center">Loading product…</div>;
  if (!product)
    return (
      <div className="page-shell py-20 text-center">
        <h1 className="text-3xl font-black">Product not found</h1>
        <Link to="/products" className="mt-4 inline-block text-brand-600">
          Return to shop
        </Link>
      </div>
    );
  return (
    <section className="page-shell py-10">
      <Link
        to="/products"
        className="inline-flex items-center gap-2 text-sm font-semibold text-slate-500 hover:text-brand-600"
      >
        <ArrowLeft size={16} />
        Back to products
      </Link>
      <div className="mt-7 grid gap-10 lg:grid-cols-2">
        <div
          className={`grid min-h-96 place-items-center rounded-[2rem] bg-gradient-to-br ${product.accent}`}
        >
          <span className="text-[9rem]">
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
        </div>
        <div className="flex flex-col justify-center">
          <p className="text-sm font-bold uppercase tracking-widest text-brand-600">
            {product.category}
          </p>
          <h1 className="mt-3 text-4xl font-black tracking-tight sm:text-5xl">
            {product.name}
          </h1>
          <div className="mt-4 flex items-center gap-2 text-sm">
            <Star className="fill-amber-400 text-amber-400" size={17} />
            <b>{product.rating}</b>
            <span className="text-slate-400">· In stock</span>
          </div>
          <p className="mt-6 text-lg leading-8 text-slate-600">
            {product.description}
          </p>
          <div className="mt-7 text-3xl font-black">
            ${product.price.toFixed(2)}
          </div>
          <div className="mt-7 flex flex-wrap gap-3">
          <button
            onClick={async () => dispatch(replaceCart(await setCartItem(product.id, 1)))}
            className="focus-ring inline-flex items-center justify-center gap-2 rounded-full bg-ink px-7 py-4 font-bold text-white hover:bg-brand-600"
          >
            <ShoppingBag size={19} />
            Add to cart
          </button>
          <button disabled={saving || saved} onClick={async () => { setSaving(true); try { const quote = await getProductQuote(product.id); await saveProduct(product.id, quote.variantId); setSaved(true); } finally { setSaving(false); } }} className="focus-ring inline-flex items-center gap-2 rounded-full border px-6 py-4 font-bold disabled:opacity-50"><Heart size={19} className={saved ? "fill-brand-500 text-brand-500" : ""} />{saved ? "Saved" : saving ? "Saving…" : "Save"}</button>
          </div>
          <ul className="mt-7 space-y-3 text-sm text-slate-600">
            {[
              "Free delivery over $75",
              "30-day returns",
              "Secure checkout",
            ].map((item) => (
              <li key={item} className="flex items-center gap-2">
                <Check size={16} className="text-brand-600" />
                {item}
              </li>
            ))}
          </ul>
        </div>
      </div>
    </section>
  );
}
