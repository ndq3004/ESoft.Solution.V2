import { createSlice, type PayloadAction } from '@reduxjs/toolkit'
import type { Product } from '@/types/product'

export type CartItem = Pick<Product, 'id' | 'name' | 'price' | 'accent'> & { quantity: number; variantId?: string }
type CartState = { items: CartItem[] }
const initialState: CartState = { items: [] }

const cartSlice = createSlice({
  name: 'cart', initialState,
  reducers: {
    addToCart(state, action: PayloadAction<Product>) {
      const existing = state.items.find((item) => item.id === action.payload.id)
      if (existing) existing.quantity += 1
      else state.items.push({ ...action.payload, quantity: 1 })
    },
    changeQuantity(state, action: PayloadAction<{ id: string; quantity: number }>) {
      const item = state.items.find((entry) => entry.id === action.payload.id)
      if (item) item.quantity = Math.max(1, action.payload.quantity)
    },
    removeFromCart(state, action: PayloadAction<string>) {
      state.items = state.items.filter((item) => item.id !== action.payload)
    },
    clearCart(state) { state.items = [] },
    replaceCart(state, action: PayloadAction<CartItem[]>) { state.items = action.payload },
  },
})

export const { addToCart, changeQuantity, removeFromCart, clearCart, replaceCart } = cartSlice.actions
export default cartSlice.reducer
