import { useEffect, useState } from "react";
import { Link, useParams } from "@tanstack/react-router";
import { Check, Circle, LoaderCircle, TriangleAlert } from "lucide-react";
import { getOrderWorkflow, type OrderWorkflow } from "@/features/checkout/checkoutApi";

export function OrderStatusPage() {
  const { orderId } = useParams({ from: "/orders/$orderId" });
  const [workflow, setWorkflow] = useState<OrderWorkflow | null>(null);
  const [error, setError] = useState(false);

  useEffect(() => {
    let active = true;
    const refresh = async () => {
      try { const result = await getOrderWorkflow(orderId); if (active) { setWorkflow(result); setError(false); } }
      catch { if (active) setError(true); }
    };
    void refresh();
    const timer = window.setInterval(() => { if (!workflow || !["Completed", "Compensated"].includes(workflow.sagaState)) void refresh(); }, 2500);
    return () => { active = false; window.clearInterval(timer); };
  }, [orderId, workflow?.sagaState]);

  return <section className="page-shell py-12">
    <div className="mx-auto max-w-2xl rounded-3xl border bg-white p-8">
      <h1 className="text-3xl font-black">Order progress</h1>
      <p className="mt-2 break-all text-sm text-slate-500">Order {orderId}</p>
      {error && <p className="mt-6 text-red-600">The latest status could not be loaded. Retrying…</p>}
      {!workflow && !error && <LoaderCircle className="mt-8 animate-spin" />}
      {workflow && <>
        <p className="mt-5 font-semibold">Workflow: {workflow.sagaState}</p>
        {workflow.failureReason && <p className="mt-3 rounded-xl bg-amber-50 p-4 text-amber-800"><TriangleAlert className="mr-2 inline" size={18}/>{workflow.failureReason}</p>}
        <ol className="mt-8 space-y-5">
          {workflow.stages.map(stage => <li key={stage.name} className="flex items-start gap-3">
            {stage.status === "completed" ? <Check className="text-emerald-600"/> : stage.status === "current" ? <LoaderCircle className="animate-spin text-brand-600"/> : <Circle className={stage.status === "compensated" ? "text-amber-600" : "text-slate-300"}/>} 
            <div><strong>{stage.name}</strong><div className="text-sm capitalize text-slate-500">{stage.status}</div></div>
          </li>)}
        </ol>
      </>}
      <Link to="/" className="mt-8 inline-block text-brand-600">Return home</Link>
    </div>
  </section>;
}
