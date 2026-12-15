import { useState } from "react";
import { useApiResource } from "../hooks/use-api-resource";
import { useRentals } from "../hooks/use-rentals";
import { Node, Profile, SystemStatus, Template } from "../lib/framing";
import { CreateModal } from "../components/dashboard/create-modal";
import { MyPcsBox } from "../components/dashboard/my-pcs-box";
import { Footer } from "../components/layout/footer";
import { Header } from "../components/layout/header";
import { ServerList } from "../components/dashboard/server-list";
import { StatsRow } from "../components/dashboard/stats-row";
import { SystemBox } from "../components/dashboard/system-box";

export function DashboardPage({ profile }: { profile: Profile }) {
  const system = useApiResource<SystemStatus>("/api/system");
  const templates = useApiResource<Template[]>("/api/templates");
  const loadedNodes = useApiResource<Node[]>("/api/nodes");
  const [unpairedIds, setUnpairedIds] = useState<number[]>([]);
  const nodes = loadedNodes?.filter((n) => !unpairedIds.includes(n.id)) ?? null;
  const { rentals, busyIds, notice, runAction, create } = useRentals();
  const [isModalOpen, setIsModalOpen] = useState(false);

  const activeTemplates = templates?.filter((t) => t.isActive) ?? null;
  const pcIds = new Set(nodes?.filter((n) => n.isPaired).map((n) => n.id) ?? []);
  const onAction = (id: number, action: Parameters<typeof runAction>[1]) => void runAction(id, action);

  return (
    <>
      <Header profile={profile} system={system} activePage="dashboard" onNewRental={() => setIsModalOpen(true)} />

      <main id="main" className="container page">
        <SystemBox system={system} />
        <StatsRow
          activeCount={rentals.filter((r) => r.status === "Running").length}
          templateCount={activeTemplates?.length ?? 0}
          nodeCount={nodes?.filter((n) => n.isOnline).length ?? 0}
        />

        <ServerList
          rentals={rentals.filter((r) => !pcIds.has(r.node.id))}
          hasAnyServers={rentals.length > 0}
          busyIds={busyIds}
          notice={notice}
          onAction={onAction}
        >
          <MyPcsBox
            nodes={nodes}
            rentals={rentals}
            busyIds={busyIds}
            onAction={onAction}
            onUnpaired={(id) => setUnpairedIds((ids) => [...ids, id])}
          />
        </ServerList>
      </main>

      <Footer />

      <CreateModal
        isOpen={isModalOpen}
        templates={activeTemplates}
        nodes={nodes}
        onClose={() => setIsModalOpen(false)}
        onCreate={create}
      />
    </>
  );
}
