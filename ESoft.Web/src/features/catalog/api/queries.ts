import { queryOptions } from "@tanstack/react-query";
import { getProduct, getProducts } from "./products";
import { searchProducts, type SearchParams } from "./search";

export const productQueries = {
  all: () => queryOptions({ queryKey: ["products"], queryFn: getProducts }),
  detail: (id: string) =>
    queryOptions({ queryKey: ["products", id], queryFn: () => getProduct(id) }),
  search: (params: SearchParams) =>
    queryOptions({ queryKey: ["product-search", params], queryFn: () => searchProducts(params) }),
};
