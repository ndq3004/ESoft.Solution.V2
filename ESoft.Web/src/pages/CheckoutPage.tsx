import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import { useEffect, useState } from "react";
import { Link } from "@tanstack/react-router";
import { ArrowLeft, LockKeyhole } from "lucide-react";
import { checkoutSchema, type CheckoutForm } from "@/features/checkout/schema";
import { useAppDispatch, useAppSelector } from "@/app/store/hooks";
import { selectCartItems, selectCartTotal } from "@/features/cart/selectors";
import { clearCart } from "@/features/cart/cartSlice";
import { clearAuthenticatedCart } from "@/features/cart/cartApi";
import { getSavedAddresses, previewCheckout, submitCheckout, type CheckoutPreview, type DemoOrder, type SavedAddress } from "@/features/checkout/checkoutApi";

const fields: {
  name: keyof CheckoutForm;
  label: string;
  type?: string;
  placeholder: string;
}[] = [
  {
    name: "email",
    label: "Email",
    type: "email",
    placeholder: "you@example.com",
  },
  { name: "fullName", label: "Full name", placeholder: "Alex Morgan" },
  {
    name: "address",
    label: "Street address",
    placeholder: "123 Market Street",
  },
  { name: "city", label: "City", placeholder: "Bangkok" },
  { name: "postalCode", label: "Postal code", placeholder: "10110" },
];
export function CheckoutPage() {
  const items = useAppSelector(selectCartItems);
  const total = useAppSelector(selectCartTotal);
  const dispatch = useAppDispatch();
  const [order, setOrder] = useState<DemoOrder | null>(null);
  const [preview, setPreview] = useState<CheckoutPreview | null>(null);
  const [submitError, setSubmitError] = useState<string | null>(null);
  const [savedAddresses, setSavedAddresses] = useState<SavedAddress[]>([]);
  const [coupon, setCoupon] = useState("");
  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<CheckoutForm>({ resolver: zodResolver(checkoutSchema) });
  useEffect(() => { getSavedAddresses().then(setSavedAddresses).catch(() => setSavedAddresses([])); }, []);
  const onSubmit = async (data: CheckoutForm) => {
    setSubmitError(null);
    try {
      if (!preview) {
        setPreview(await previewCheckout({ ...data, promotionCodes: coupon.trim() ? [coupon.trim()] : [] }));
        return;
      }
      const result = await submitCheckout({ ...data, promotionCodes: coupon.trim() ? [coupon.trim()] : [] });
      await clearAuthenticatedCart(items);
      dispatch(clearCart());
      setOrder(result);
    } catch {
      setSubmitError("Checkout could not be submitted. Please try again.");
    }
  };
  if (!items.length && !order)
    return (
      <section className="page-shell py-24 text-center">
        <h1 className="text-3xl font-black">Your cart is empty.</h1>
        <Link to="/products" className="mt-5 inline-block text-brand-600">
          Shop products
        </Link>
      </section>
    );
  if (order)
    return (
      <section className="page-shell py-24 text-center">
        <div className="mx-auto max-w-xl rounded-3xl border bg-white p-10">
          <h1 className="text-3xl font-black">Order submitted.</h1>
          <p className="mt-4 leading-7 text-slate-500">
            Your order <strong>{order.orderId}</strong> was accepted with status {order.status} for
            ${order.totalAmount.toFixed(2)}. The Cart has been cleared.
          </p>
          <Link
            to="/orders/$orderId"
            params={{ orderId: order.orderId }}
            className="mt-6 inline-block rounded-full bg-brand-500 px-6 py-3 font-bold text-white"
          >
            Track order
          </Link>
          <Link
            to="/"
            className="ml-3 mt-6 inline-block rounded-full bg-ink px-6 py-3 font-bold text-white"
          >
            Return home
          </Link>
        </div>
      </section>
    );
  return (
    <section className="page-shell py-10">
      <Link
        to="/cart"
        className="inline-flex items-center gap-2 text-sm font-semibold text-slate-500"
      >
        <ArrowLeft size={16} />
        Back to cart
      </Link>
      <div className="mt-7 grid gap-8 lg:grid-cols-[1fr_380px]">
        <div>
          <h1 className="text-4xl font-black">Checkout</h1>
          <p className="mt-2 text-slate-500">Shipping information</p>
          <form
            onSubmit={handleSubmit(onSubmit)}
            className="mt-7 grid gap-5 rounded-3xl border bg-white p-6 sm:grid-cols-2"
          >
            {fields.map((field) => (
              <label
                key={field.name}
                className={
                  field.name === "email" || field.name === "address"
                    ? "sm:col-span-2"
                    : ""
                }
              >
                <span className="text-sm font-bold">{field.label}</span>
                <input
                  {...register(field.name)}
                  type={field.type ?? "text"}
                  placeholder={field.placeholder}
                  className="focus-ring mt-2 w-full rounded-xl border border-slate-200 px-4 py-3"
                />
                <span className="mt-1 block min-h-5 text-xs text-red-600">
                  {errors[field.name]?.message}
                </span>
              </label>
            ))}
            {savedAddresses.filter((x) => x.canShip).length > 0 && (
              <label className="sm:col-span-2">
                <span className="text-sm font-bold">Saved shipping address</span>
                <select {...register("savedShippingAddressId")} className="focus-ring mt-2 w-full rounded-xl border border-slate-200 px-4 py-3">
                  <option value="">Enter a one-time address</option>
                  {savedAddresses.filter((x) => x.canShip).map((address) => <option key={address.id} value={address.id}>{address.label}{address.isDefaultShipping ? " (default)" : ""} — {address.line1}, {address.city}</option>)}
                </select>
              </label>
            )}
            <label className="sm:col-span-2">
              <span className="text-sm font-bold">Coupon code</span>
              <input value={coupon} onChange={(event) => { setCoupon(event.target.value.toUpperCase()); setPreview(null); }} placeholder="SAVE10" className="focus-ring mt-2 w-full rounded-xl border border-slate-200 px-4 py-3" />
            </label>
            {submitError && <p className="sm:col-span-2 text-sm text-red-600">{submitError}</p>}
            <button disabled={isSubmitting} className="focus-ring inline-flex items-center justify-center gap-2 rounded-full bg-brand-500 px-6 py-3.5 font-bold text-white hover:bg-brand-600 disabled:cursor-wait disabled:opacity-70 sm:col-span-2">
              <LockKeyhole size={17} />
              {isSubmitting ? "Working…" : preview ? "Confirm and submit order" : "Review order"}
            </button>
          </form>
        </div>
        <aside className="h-fit rounded-3xl border bg-white p-6">
          <h2 className="font-bold">{preview ? "Server-verified summary" : "Your order"} · {items.length} items</h2>
          <div className="mt-5 space-y-3">
            {(preview?.lines ?? items).map((item) => (
              <div key={`${"id" in item ? item.id : item.productId}-${item.variantId ?? ""}`} className="flex justify-between gap-3 text-sm">
                <span className="text-slate-600">
                  {item.quantity} × {"name" in item ? item.name : item.displayName}
                </span>
                <b>${("lineTotal" in item ? item.lineTotal : item.quantity * item.price).toFixed(2)}</b>
              </div>
            ))}
          </div>
          {preview && <div className="mt-5 space-y-2 border-t pt-5 text-sm text-slate-600">
            <div className="flex justify-between"><span>Subtotal</span><span>${preview.subtotal.toFixed(2)}</span></div>
            <div className="flex justify-between"><span>Discount</span><span>-${preview.discountTotal.toFixed(2)}</span></div>
            <div className="flex justify-between"><span>Tax</span><span>${preview.taxTotal.toFixed(2)}</span></div>
            <div className="flex justify-between"><span>Shipping</span><span>${preview.shippingTotal.toFixed(2)}</span></div>
            {preview.appliedPromotions?.map((promotion) => <div key={promotion.promotionId} className="flex justify-between text-brand-700"><span>{promotion.code}{promotion.freeShipping ? " · Free shipping" : ""}</span><span>Applied</span></div>)}
            {preview.promotionRejections?.map((rejection) => <p key={rejection.code} className="text-red-600">{rejection.code}: {rejection.reason}</p>)}
          </div>}
          <div className="mt-5 flex justify-between border-t pt-5 text-lg font-black">
            <span>Total</span>
            <span>${(preview?.total ?? total + (total >= 75 ? 0 : 8)).toFixed(2)}</span>
          </div>
        </aside>
      </div>
    </section>
  );
}
