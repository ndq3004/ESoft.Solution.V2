import { z } from 'zod'

export const checkoutSchema = z.object({
  email: z.email('Enter a valid email address'),
  fullName: z.string().min(2, 'Enter your full name'),
  address: z.string(),
  city: z.string(),
  postalCode: z.string(),
  savedShippingAddressId: z.string().uuid().optional().or(z.literal('')),
})
export type CheckoutForm = z.infer<typeof checkoutSchema>
