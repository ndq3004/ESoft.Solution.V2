export function AboutPage() {
  return (
    <section className="page-shell py-20">
      <div className="mx-auto max-w-3xl text-center">
        <p className="text-sm font-bold uppercase tracking-widest text-brand-600">
          Our approach
        </p>
        <h1 className="mt-3 text-5xl font-black tracking-tight">
          Less noise. Better choices.
        </h1>
        <p className="mt-6 text-lg leading-8 text-slate-600">
          ESoft is a storefront skeleton designed around clear ownership of
          state. Product data is cached by TanStack Query, the cart lives in
          Redux, and shareable filters live in the URL through TanStack Router.
        </p>
      </div>
    </section>
  );
}
