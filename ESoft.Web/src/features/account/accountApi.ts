import axios from "axios";

const baseUrl = import.meta.env.VITE_API_BASE_URL ?? "http://localhost:5100/api/v1";
const auth = () => ({ Authorization: `Bearer ${localStorage.getItem("esoft_access_token") ?? ""}` });
export type Address = { id: string; label: string; recipient: string; line1: string; city: string; postalCode: string; countryCode: string; canShip: boolean; canBill: boolean; isDefaultShipping: boolean; isDefaultBilling: boolean };
export type Profile = { id: string; name: string; email: string; version: number };
export async function getProfile() { return (await axios.get<Profile>(`${baseUrl}/customers/me`, { headers: auth() })).data; }
export async function getAddresses() { return (await axios.get<Address[]>(`${baseUrl}/customers/me/addresses`, { headers: auth() })).data; }
export async function addAddress(input: Omit<Address, "id" | "isDefaultShipping" | "isDefaultBilling">) { return (await axios.post<Address>(`${baseUrl}/customers/me/addresses`, input, { headers: auth() })).data; }
