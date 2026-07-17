import { describe, expect, it } from 'vitest'
import reducer, { addToCart, changeQuantity, removeFromCart } from './cartSlice'
import { demoProducts } from '@/features/catalog/api/products'

describe('cart reducer', () => {
  it('adds products and increases an existing quantity', () => {
    const once = reducer(undefined, addToCart(demoProducts[0]))
    const twice = reducer(once, addToCart(demoProducts[0]))
    expect(twice.items).toHaveLength(1)
    expect(twice.items[0].quantity).toBe(2)
  })

  it('changes quantity and removes a product', () => {
    const added = reducer(undefined, addToCart(demoProducts[1]))
    const changed = reducer(added, changeQuantity({ id: demoProducts[1].id, quantity: 3 }))
    expect(changed.items[0].quantity).toBe(3)
    expect(reducer(changed, removeFromCart(demoProducts[1].id)).items).toEqual([])
  })
})
