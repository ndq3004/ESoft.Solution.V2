# Product, Variant, and SKU Wording Design

## Purpose

Clarify Feature 1 so that SKU ownership is defined at the sellable product-variant level rather than at the product level.

## Domain wording

- A product contains one or more variants.
- Each sellable variant has one unique SKU.
- Variant-specific data may include attributes, price, images, inventory status, and active status.
- A product without customer-selectable options uses one default variant, so downstream services always work with the same Product–Variant–SKU model.
- `VariantId` remains the stable technical identifier; SKU is the unique business identifier used by catalog and inventory operations.

## Requirements change

Replace the ambiguous Feature 1 sentence that assigns a unique SKU to each product with:

> A product shall contain one or more variants. Each sellable variant shall have a unique SKU and may define variant-specific attributes, price, images, inventory status, and active status. A product without customer-selectable options shall use a single default variant.

Replace the first Feature 1 acceptance criterion with:

> An authorized catalog administrator can create and update products and variants, and the system enforces a unique SKU for every sellable variant.

## Synchronization scope

Apply the same Feature 1 wording to:

1. `Requirements.md`.
2. GitHub issue `#2`, `[Feature 1] Product Catalog Management`.

No source code, other requirement sections, or other GitHub issues are changed.

## Verification

- The old product-level unique-SKU wording no longer appears in Feature 1.
- The revised description and acceptance criterion match exactly between `Requirements.md` and issue `#2`.
- The issue continues to reference foundation issue `#1`.
