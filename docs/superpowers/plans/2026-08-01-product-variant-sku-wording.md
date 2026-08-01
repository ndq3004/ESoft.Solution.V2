# Product, Variant, and SKU Wording Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Clarify that each sellable product variant, rather than each product, owns one unique SKU and synchronize that wording between `Requirements.md` and GitHub issue `#2`.

**Architecture:** This is a documentation-only change. Update the Feature 1 description and its first acceptance criterion locally, then replace the corresponding GitHub issue body while preserving its foundation reference and all unaffected Feature 1 content.

**Tech Stack:** Markdown, GitHub Issues

## Global Constraints

- A product contains one or more variants.
- Each sellable variant has one unique SKU.
- A product without customer-selectable options uses one default variant.
- `VariantId` remains the stable technical identifier; SKU remains the unique business identifier.
- Do not change source code, other requirement sections, or other GitHub issues.

---

### Task 1: Update Feature 1 wording locally

**Files:**
- Modify: `Requirements.md`, section `## 1. Product Catalog Management`

**Interfaces:**
- Consumes: Approved wording from `docs/superpowers/specs/2026-08-01-product-variant-sku-wording-design.md`.
- Produces: The canonical Feature 1 Markdown body used to update GitHub issue `#2`.

- [ ] **Step 1: Replace the ambiguous product-level SKU sentence**

Replace:

```markdown
Each product shall support a unique SKU, name, description, category, brand, price, images, attributes, variants, inventory status, and active status.
```

With:

```markdown
A product shall contain one or more variants. Each sellable variant shall have a unique SKU and may define variant-specific attributes, price, images, inventory status, and active status. A product without customer-selectable options shall use a single default variant.
```

- [ ] **Step 2: Replace the first acceptance criterion**

Replace:

```markdown
- An authorized catalog administrator can create and update products and variants with unique SKU validation.
```

With:

```markdown
- An authorized catalog administrator can create and update products and variants, and the system enforces a unique SKU for every sellable variant.
```

- [ ] **Step 3: Verify the local Feature 1 section**

Run a focused text search over `Requirements.md` and confirm:

```text
Old product-level SKU sentence: 0 matches
New variant-level SKU sentence: 1 match
New acceptance criterion: 1 match
```

### Task 2: Synchronize GitHub issue #2

**Files:**
- Modify externally: `https://github.com/ndq3004/ESoft.Solution.V2/issues/2`

**Interfaces:**
- Consumes: The complete updated Feature 1 section from `Requirements.md`.
- Produces: GitHub issue `#2` whose Feature 1 content matches the local canonical source.

- [ ] **Step 1: Build the issue body**

Preserve this first line:

```markdown
Related foundation feature: #1
```

Append the complete updated `## 1. Product Catalog Management` section from `Requirements.md`.

- [ ] **Step 2: Update issue #2**

Keep the existing title unchanged:

```text
[Feature 1] Product Catalog Management
```

Replace only the issue body with the content constructed in Step 1.

- [ ] **Step 3: Verify synchronization**

Read issue `#2` back from GitHub and confirm:

```text
Issue title unchanged: yes
Foundation reference #1 preserved: yes
Issue Feature 1 section equals Requirements.md Feature 1 section: yes
Old product-level SKU sentence: 0 matches
```

- [ ] **Step 4: Review workspace scope**

Confirm the implementation changes only `Requirements.md`; preserve the existing unrelated modifications in `ESoft.Orders/ESoft.Orders.API/Controllers/OrdersController.cs`, `Steps_Apply_Skills_Superpowers_Speckit.md`, and `Steps_Apply_Skills_Superpowers_Speckit_vi.md`.
