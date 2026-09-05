import {
  createRootRoute,
  createRoute,
  createRouter,
} from "@tanstack/react-router";
import { AppLayout } from "@/components/layout/AppLayout";
import { HomePage } from "@/pages/HomePage";
import { ProductsPage } from "@/pages/ProductsPage";
import { ProductDetailPage } from "@/pages/ProductDetailPage";
import { CartPage } from "@/pages/CartPage";
import { CheckoutPage } from "@/pages/CheckoutPage";
import { AboutPage } from "@/pages/AboutPage";
import { NotFoundPage } from "@/pages/NotFoundPage";
import { OrderStatusPage } from "@/pages/OrderStatusPage";
import { AccountPage } from "@/pages/AccountPage";
import { WishlistPage } from "@/pages/WishlistPage";

const rootRoute = createRootRoute({
  component: AppLayout,
  notFoundComponent: NotFoundPage,
});
const indexRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: "/",
  component: HomePage,
});
const productsRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: "/products",
  validateSearch: (
    search: Record<string, unknown>,
  ): { q?: string; category?: string; brand?: string; minPrice?: number; maxPrice?: number; inStock?: boolean; sort?: "relevance" | "priceAscending" | "priceDescending" | "rating" | "newest"; page?: number } => ({
    q: typeof search.q === "string" ? search.q : undefined,
    category: typeof search.category === "string" ? search.category : undefined,
    brand: typeof search.brand === "string" ? search.brand : undefined,
    minPrice: typeof search.minPrice === "number" ? search.minPrice : undefined,
    maxPrice: typeof search.maxPrice === "number" ? search.maxPrice : undefined,
    inStock: typeof search.inStock === "boolean" ? search.inStock : undefined,
    sort: ["relevance", "priceAscending", "priceDescending", "rating", "newest"].includes(String(search.sort))
      ? String(search.sort) as "relevance" | "priceAscending" | "priceDescending" | "rating" | "newest"
      : undefined,
    page: typeof search.page === "number" && search.page > 0 ? search.page : undefined,
  }),
  component: ProductsPage,
});
const productRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: "/products/$productId",
  component: ProductDetailPage,
});
const cartRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: "/cart",
  component: CartPage,
});
const checkoutRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: "/checkout",
  component: CheckoutPage,
});
const orderStatusRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: "/orders/$orderId",
  component: OrderStatusPage,
});
const accountRoute = createRoute({ getParentRoute: () => rootRoute, path: "/account", component: AccountPage });
const wishlistRoute = createRoute({ getParentRoute: () => rootRoute, path: "/wishlist", component: WishlistPage });
const aboutRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: "/about",
  component: AboutPage,
});
const routeTree = rootRoute.addChildren([
  indexRoute,
  productsRoute,
  productRoute,
  cartRoute,
  checkoutRoute,
  orderStatusRoute,
  accountRoute,
  wishlistRoute,

  aboutRoute,
]);
export const router = createRouter({
  routeTree,
  defaultPreload: "intent",
  scrollRestoration: true,
});
declare module "@tanstack/react-router" {
  interface Register {
    router: typeof router;
  }
}
