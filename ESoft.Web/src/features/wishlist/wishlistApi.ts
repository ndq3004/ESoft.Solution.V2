import axios from "axios";

const baseUrl = import.meta.env.VITE_API_BASE_URL ?? "http://localhost:5100/api/v1";
const token = () => localStorage.getItem("esoft_access_token") ?? localStorage.getItem("esoft-access-token") ?? "";
const auth = () => ({ Authorization: `Bearer ${token()}` });

export type WishlistSummary = { id: string; name: string; isDefault: boolean; itemCount?: number; version: number };
export type WishlistItem = {
  id: string; productId: string; variantId: string; desiredQuantity: number;
  priceDropAlertEnabled: boolean; backInStockAlertEnabled: boolean; savedAtUtc: string; version: number;
  catalogStatus: string; productName?: string; sku?: string; currentUnitPrice?: number; currency?: string;
  priceVersion?: string; availability?: string; availabilityAsOfUtc?: string; isSellable?: boolean;
};
export type Wishlist = { id: string; name: string; isDefault: boolean; items: WishlistItem[]; version: number };
export type MoveResult = { wishlistId: string; wishlistItemId: string; productId: string; variantId: string; quantity: number; productName: string; sku: string; unitPrice: number; currency: string; priceVersion: string; quotedAtUtc: string; cartSubtotal: number; completedAtUtc: string };
const config = () => ({ headers: auth() });
export async function listWishlists() { return (await axios.get<WishlistSummary[]>(`${baseUrl}/customers/me/wishlists`, config())).data; }
export async function createWishlist(name = "Saved items") { return (await axios.post<WishlistSummary>(`${baseUrl}/customers/me/wishlists`, { name }, config())).data; }
export async function getWishlist(id: string) { return (await axios.get<Wishlist>(`${baseUrl}/customers/me/wishlists/${id}`, config())).data; }
export async function deleteWishlistItem(wishlistId: string, itemId: string, version: number) { await axios.delete(`${baseUrl}/customers/me/wishlists/${wishlistId}/items/${itemId}`, { headers: { ...auth(), "If-Match": `"${version}"` } }); }
export async function saveVariant(wishlistId: string, productId: string, variantId: string, desiredQuantity = 1) { return (await axios.put<WishlistItem>(`${baseUrl}/customers/me/wishlists/${wishlistId}/items/${variantId}`, { productId, desiredQuantity }, config())).data; }
export async function moveWishlistItem(wishlistId: string, itemId: string) { return (await axios.post<MoveResult>(`${baseUrl}/customers/me/wishlists/${wishlistId}/items/${itemId}/move-to-cart`, undefined, { headers: { ...auth(), "Idempotency-Key": crypto.randomUUID() } })).data; }
export async function saveProduct(productId: string, variantId: string) {
  let lists = await listWishlists();
  let list = lists.find(x => x.isDefault) ?? lists[0];
  if (!list) list = await createWishlist();
  return saveVariant(list.id, productId, variantId);
}


