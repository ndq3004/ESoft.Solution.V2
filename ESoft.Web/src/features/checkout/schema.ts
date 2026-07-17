import { z } from 'zod'

export const checkoutSchema = z.object({
  email: z.email('Enter a valid email address'),
  fullName: z.string().min(2, 'Enter your full name'),
  address: z.string().min(6, 'Enter a complete shipping address'),
  city: z.string().min(2, 'Enter your city'),
  postalCode: z.string().min(3, 'Enter a valid postal code'),
})
export type CheckoutForm = z.infer<typeof checkoutSchema>
