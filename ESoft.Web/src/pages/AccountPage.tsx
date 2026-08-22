import { useEffect, useState } from "react";
import type { FormEvent } from "react";
import { addAddress, getAddresses, getProfile, type Address, type Profile } from "@/features/account/accountApi";

export function AccountPage() {
  const [profile, setProfile] = useState<Profile | null>(null);
  const [addresses, setAddresses] = useState<Address[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [label, setLabel] = useState("");
  const [line1, setLine1] = useState("");
  const [city, setCity] = useState("");
  const [postalCode, setPostalCode] = useState("");
  useEffect(() => { Promise.all([getProfile(), getAddresses()]).then(([p, a]) => { setProfile(p); setAddresses(a); }).catch(() => setError("Sign in to view your account.")); }, []);
  if (error) return <section className="page-shell py-24 text-center"><h1 className="text-3xl font-black">Account</h1><p className="mt-3 text-slate-500">{error}</p></section>;
  const saveAddress = async (event: FormEvent) => { event.preventDefault(); const address = await addAddress({ label, recipient: profile?.name ?? "Customer", line1, city, postalCode, countryCode: "TH", canShip: true, canBill: true }); setAddresses(current => [...current, address]); setLabel(""); setLine1(""); setCity(""); setPostalCode(""); };
  return <section className="page-shell py-12"><h1 className="text-4xl font-black">Your account</h1><div className="mt-8 grid gap-8 lg:grid-cols-2"><div className="rounded-3xl border bg-white p-6"><h2 className="text-xl font-bold">Profile</h2>{profile && <dl className="mt-4 space-y-3 text-sm"><div><dt className="text-slate-500">Name</dt><dd className="font-semibold">{profile.name}</dd></div><div><dt className="text-slate-500">Email</dt><dd className="font-semibold">{profile.email}</dd></div></dl>}</div><div className="rounded-3xl border bg-white p-6"><h2 className="text-xl font-bold">Saved addresses</h2>{addresses.length === 0 ? <p className="mt-4 text-sm text-slate-500">No saved addresses yet.</p> : <ul className="mt-4 space-y-3">{addresses.map(a => <li key={a.id} className="rounded-xl border p-4 text-sm"><b>{a.label}</b><div>{a.recipient}, {a.line1}, {a.city} {a.postalCode}</div>{a.isDefaultShipping && <span className="text-xs text-brand-600">Default shipping</span>}</li>)}</ul>}<form onSubmit={saveAddress} className="mt-6 grid gap-2"><input required value={label} onChange={e => setLabel(e.target.value)} placeholder="Label (Home)" className="rounded-xl border px-3 py-2" /><input required value={line1} onChange={e => setLine1(e.target.value)} placeholder="Street address" className="rounded-xl border px-3 py-2" /><div className="grid grid-cols-2 gap-2"><input required value={city} onChange={e => setCity(e.target.value)} placeholder="City" className="rounded-xl border px-3 py-2" /><input required value={postalCode} onChange={e => setPostalCode(e.target.value)} placeholder="Postal code" className="rounded-xl border px-3 py-2" /></div><button className="rounded-full bg-brand-500 px-4 py-2 font-bold text-white">Save address</button></form></div></div></section>;
}

