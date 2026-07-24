import { Link } from "@tanstack/react-router";
export function NotFoundPage() {
  return (
    <section className="page-shell py-24 text-center">
      <p className="text-7xl font-black text-brand-100">404</p>
      <h1 className="mt-3 text-3xl font-black">That page wandered off.</h1>
      <Link
        to="/"
        className="mt-6 inline-block rounded-full bg-ink px-6 py-3 font-bold text-white"
      >
        Go home
      </Link>
    </section>
  );
}
