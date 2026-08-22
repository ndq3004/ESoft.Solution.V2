export const product = {
  productId: __ENV.PRODUCT_ID || '6e19c91b-b5d6-4940-a3b9-a3bd25d370c1',
  variantId: __ENV.VARIANT_ID || '16b7cb66-7c82-4e0d-aeb4-a1b26a968901',
};

export const baseUrl = (__ENV.BASE_URL || 'http://localhost:5057').replace(/\/$/, '');
