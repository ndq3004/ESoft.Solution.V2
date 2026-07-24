import { queryOptions } from "@tanstack/react-query";
import { getProduct, getProducts } from "./products";

export const productQueries = {
  all: () => queryOptions({ queryKey: ["products"], queryFn: getProducts }),
  detail: (id: string) =>
    queryOptions({ queryKey: ["products", id], queryFn: () => getProduct(id) }),
};
