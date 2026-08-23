import axios from "axios";

const baseUrl = import.meta.env.VITE_API_BASE_URL ?? "http://localhost:5100/api/v1";
const auth = () => ({ Authorization: `Bearer ${localStorage.getItem("esoft_access_token") ?? ""}` });
export type Address = { id: string; label: string; recipient: string; line1: string; city: string; postalCode: string; countryCode: string; canShip: boolean; canBill: boolean; isDefaultShipping: boolean; isDefaultBilling: boolean };
export type Profile = { id: string; name: string; email: string; version: number };
export type Preferences = { locale: string; marketingEmailsEnabled: boolean; version: number };
export type OrderSummary = { orderId: string; status: string; totalAmount: number; currency: string; submittedAtUtc: string };
export type OrderHistory = { items: OrderSummary[]; page: number; pageSize: number; totalCount: number };
export async function getProfile() { return (await axios.get<Profile>(`${baseUrl}/customers/me`, { headers: auth() })).data; }
export async function getAddresses() { return (await axios.get<Address[]>(`${baseUrl}/customers/me/addresses`, { headers: auth() })).data; }
export async function addAddress(input: Omit<Address, "id" | "isDefaultShipping" | "isDefaultBilling">) { return (await axios.post<Address>(`${baseUrl}/customers/me/addresses`, input, { headers: auth() })).data; }
export async function getPreferences() { return (await axios.get<Preferences>(`${baseUrl}/customers/me/preferences`, { headers: auth() })).data; }
export async function updatePreferences(input: Preferences) { return (await axios.put<Preferences>(`${baseUrl}/customers/me/preferences`, input, { headers: { ...auth(), "If-Match": `"${input.version}"` } })).data; }
export async function getOrderHistory() { const ordersUrl = import.meta.env.VITE_ORDERS_API_BASE_URL ?? baseUrl; return (await axios.get<OrderHistory>(`${ordersUrl}/orders/me`, { headers: auth() })).data; }
