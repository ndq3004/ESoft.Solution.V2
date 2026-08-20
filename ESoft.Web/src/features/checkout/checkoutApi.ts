import axios from "axios";
import { cartSessionHeaders, checkoutSnapshot } from "@/features/cart/cartApi";

const baseUrl = import.meta.env.VITE_ORDERS_API_BASE_URL ?? "http://localhost:5057/api/v1";
export type DemoOrder = { orderId: string; totalAmount: number; status: string };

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
