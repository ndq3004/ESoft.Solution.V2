import axios from "axios";
import { cartSessionHeaders, checkoutSnapshot } from "@/features/cart/cartApi";

const baseUrl = import.meta.env.VITE_ORDERS_API_BASE_URL ?? "http://localhost:5057/api/v1";
export type DemoOrder = { orderId: string; totalAmount: number; status: string };
export type OrderWorkflow = {
  orderId: string; correlationId: string; orderStatus: string; sagaState: string;
  paymentId?: string; shipmentId?: string; failureReason?: string;
  stages: Array<{ name: string; status: "pending" | "current" | "completed" | "compensated"; detail?: string }>;
};

export async function getOrderWorkflow(orderId: string): Promise<OrderWorkflow> {
  const token = accessToken();
  if (!token) throw new Error("Sign in is required.");
  return (await axios.get<OrderWorkflow>(`${baseUrl}/order-workflows/${orderId}`, {
    headers: { Authorization: `Bearer ${token}` },
  })).data;
}

type CheckoutDetails = { email: string; fullName: string; address: string; city: string; postalCode: string };
const accessToken = () => localStorage.getItem("esoft-access-token");
const idempotencyStorageKey = "esoft-checkout-idempotency-key";
const productionRequest = (details: CheckoutDetails) => ({
  contactEmail: details.email,
  contactName: details.fullName,
  shippingAddress: `${details.address}, ${details.city} ${details.postalCode}`,
  billingAddress: `${details.address}, ${details.city} ${details.postalCode}`,
  shippingMethod: "Standard",
  paymentMethod: "DemoCard",
});

export type CheckoutPreview = {
  lines: Array<{ productId: string; variantId: string; displayName: string; quantity: number; unitPrice: number; lineTotal: number; currency: string }>;
  subtotal: number; discountTotal: number; taxTotal: number; shippingTotal: number; total: number; currency: string; calculatedAtUtc: string;
};

export async function previewCheckout(details: CheckoutDetails): Promise<CheckoutPreview> {
  const token = accessToken();
  if (!token) throw new Error("Sign in is required for checkout.");
  return (await axios.post<CheckoutPreview>(`${baseUrl}/checkout/preview`, productionRequest(details), {
    headers: { Authorization: `Bearer ${token}` },
  })).data;
}

export async function submitCheckout(details: CheckoutDetails): Promise<DemoOrder> {
  const token = accessToken();
  if (!token) throw new Error("Sign in is required for checkout.");
  let idempotencyKey = sessionStorage.getItem(idempotencyStorageKey);
  if (!idempotencyKey) {
    idempotencyKey = crypto.randomUUID();
    sessionStorage.setItem(idempotencyStorageKey, idempotencyKey);
  }
  const response = await axios.post<DemoOrder>(`${baseUrl}/checkout/submit`, productionRequest(details), {
    headers: { Authorization: `Bearer ${token}`, "Idempotency-Key": idempotencyKey },
  });
  sessionStorage.removeItem(idempotencyStorageKey);
  return response.data;
}

export async function submitDemoOrder(shipToAddress: string): Promise<DemoOrder> {
  const snapshot = await checkoutSnapshot();
  const idempotencyKey = crypto.randomUUID();
  const response = await axios.post<DemoOrder>(`${baseUrl}/demo-checkout`, {
    shipToAddress,
    lines: snapshot.items.map((item) => ({
      productId: item.productId,
      variantId: item.variantId,
      quantity: item.quantity,
    })),
  }, {
    headers: { ...cartSessionHeaders(), "Idempotency-Key": idempotencyKey },
  });
  return response.data;
}
