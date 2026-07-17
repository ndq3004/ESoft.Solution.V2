import { configureStore } from '@reduxjs/toolkit'
import cartReducer from '@/features/cart/cartSlice'

const loadCart = () => {
  try {
    const saved = localStorage.getItem('esoft-cart')
    return saved ? { cart: JSON.parse(saved) } : undefined
  } catch { return undefined }
}

export const store = configureStore({
  reducer: { cart: cartReducer },
  preloadedState: loadCart(),
  devTools: import.meta.env.DEV,
})

store.subscribe(() => localStorage.setItem('esoft-cart', JSON.stringify(store.getState().cart)))

export type RootState = ReturnType<typeof store.getState>
export type AppDispatch = typeof store.dispatch
