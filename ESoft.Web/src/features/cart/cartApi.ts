import axios from "axios";
import type { CartItem } from "./cartSlice";

const baseUrl = import.meta.env.VITE_CART_API_BASE_URL ?? "http://localhost:5102/api/v1";
const sessionKey = "esoft-cart-session";
function session() { let value = localStorage.getItem(sessionKey); if (!value) { value = crypto.randomUUID(); localStorage.setItem(sessionKey, value); } return value; }
type Response = { items: Array<{ productId: string; variantId: string; productName: string; unitPrice: number; quantity: number }> };
export type CheckoutSnapshot = { items: Array<{ productId: string; variantId: string; quantity: number }>; subtotal: number; currency?: string; validatedAtUtc: string };
const toItems = (response: Response): CartItem[] => response.items.map(item => ({ id: item.productId, variantId: item.variantId, name: item.productName, price: item.unitPrice, quantity: item.quantity, accent: "from-slate-100 to-slate-200" }));
export const cartSessionHeaders = () => ({ "X-Cart-Session": session() });
const config = () => ({ headers: cartSessionHeaders() });
export async function loadCart() { return toItems((await axios.get<Response>(`${baseUrl}/guest-carts`, config())).data); }
export async function setCartItem(productId: string, quantity: number) { return toItems((await axios.put<Response>(`${baseUrl}/guest-carts/items`, { productId, quantity }, config())).data); }
export async function removeCartItem(variantId: string) { return toItems((await axios.delete<Response>(`${baseUrl}/guest-carts/items/${variantId}`, config())).data); }
export async function checkoutSnapshot() { return (await axios.post<CheckoutSnapshot>(`${baseUrl}/guest-carts/checkout-snapshot`, undefined, config())).data; }
export async function clearGuestCart() { await axios.delete(`${baseUrl}/guest-carts/items`, config()); }
export async function clearAuthenticatedCart(items: CartItem[]) {
  const token = localStorage.getItem("esoft-access-token");
  if (!token) throw new Error("Sign in is required to clear the customer Cart.");
  await Promise.all(items.filter(item => item.variantId).map(item =>
    axios.delete(`${baseUrl}/carts/me/items/${item.variantId}`, { headers: { Authorization: `Bearer ${token}` } })));
}
