import { Link } from "@tanstack/react-router";
import { useEffect } from "react";
import { ArrowRight, Minus, Plus, ShoppingBag, Trash2 } from "lucide-react";
import { useAppDispatch, useAppSelector } from "@/app/store/hooks";
import { replaceCart } from "@/features/cart/cartSlice";
import { loadCart, removeCartItem, setCartItem } from "@/features/cart/cartApi";
import { selectCartItems, selectCartTotal } from "@/features/cart/selectors";

export function CartPage() {
  const items = useAppSelector(selectCartItems);
  const total = useAppSelector(selectCartTotal);
  const dispatch = useAppDispatch();
  useEffect(() => { void loadCart().then(items => dispatch(replaceCart(items))).catch(() => undefined); }, [dispatch]);
  if (!items.length)
    return (
      <section className="page-shell py-24 text-center">
        <span className="mx-auto grid h-20 w-20 place-items-center rounded-full bg-brand-50 text-brand-600">
          <ShoppingBag size={34} />
        </span>
        <h1 className="mt-6 text-3xl font-black">
          Your cart is ready for something good.
        </h1>
        <p className="mt-3 text-slate-500">
          Explore the collection and add your favorites.
        </p>
        <Link
          to="/products"
          className="mt-7 inline-flex rounded-full bg-ink px-6 py-3 font-bold text-white hover:bg-brand-600"
        >
          Browse products
        </Link>
      </section>
    );
  return (
    <section className="page-shell py-10">
      <h1 className="text-4xl font-black tracking-tight">Your cart</h1>
      <div className="mt-8 grid gap-8 lg:grid-cols-[1fr_380px]">
        <div className="space-y-4">
          {items.map((item) => (
            <article
              key={item.id}
              className="flex gap-4 rounded-3xl border bg-white p-4"
            >
              <div
                className={`grid h-28 w-28 shrink-0 place-items-center rounded-2xl bg-gradient-to-br ${item.accent}`}
              >
                <span className="text-4xl">◈</span>
              </div>
              <div className="flex min-w-0 flex-1 flex-col justify-between py-1">
                <div className="flex justify-between gap-3">
                  <div>
                    <h2 className="font-bold">{item.name}</h2>
                    <p className="mt-1 text-sm text-slate-500">
                      ${item.price.toFixed(2)} each
                    </p>
                  </div>
                  <button
                    onClick={async () => item.variantId && dispatch(replaceCart(await removeCartItem(item.variantId)))}
                    aria-label={`Remove ${item.name}`}
                    className="h-fit rounded-full p-2 text-slate-400 hover:bg-red-50 hover:text-red-600"
                  >
                    <Trash2 size={18} />
                  </button>
                </div>
                <div className="flex items-center justify-between">
                  <div className="flex items-center rounded-full border">
                    <button
                      className="p-2"
                      aria-label="Decrease quantity"
                      onClick={async () =>
                        dispatch(replaceCart(await setCartItem(item.id, item.quantity - 1)))
                      }
                    >
                      <Minus size={15} />
                    </button>
                    <span className="w-8 text-center text-sm font-bold">
                      {item.quantity}
                    </span>
                    <button
                      className="p-2"
                      aria-label="Increase quantity"
                      onClick={async () =>
                        dispatch(replaceCart(await setCartItem(item.id, item.quantity + 1)))
                      }
                    >
                      <Plus size={15} />
                    </button>
                  </div>
                  <strong>${(item.price * item.quantity).toFixed(2)}</strong>
                </div>
              </div>
            </article>
          ))}
        </div>
        <aside className="h-fit rounded-3xl bg-ink p-6 text-white">
          <h2 className="text-xl font-bold">Order summary</h2>
          <div className="mt-6 space-y-3 border-b border-white/15 pb-5 text-sm text-slate-300">
            <div className="flex justify-between">
              <span>Subtotal</span>
              <span>${total.toFixed(2)}</span>
            </div>
            <div className="flex justify-between">
              <span>Shipping</span>
              <span>{total >= 75 ? "Free" : "$8.00"}</span>
            </div>
          </div>
          <div className="mt-5 flex justify-between text-lg font-bold">
            <span>Total</span>
            <span>${(total + (total >= 75 ? 0 : 8)).toFixed(2)}</span>
          </div>
          <Link
            to="/checkout"
            className="focus-ring mt-6 flex items-center justify-center gap-2 rounded-full bg-brand-500 px-5 py-3.5 font-bold hover:bg-brand-600"
          >
            Continue to checkout <ArrowRight size={18} />
          </Link>
          <p className="mt-4 text-center text-xs text-slate-400">
            Taxes calculated at checkout
          </p>
        </aside>
      </div>
    </section>
  );
}
