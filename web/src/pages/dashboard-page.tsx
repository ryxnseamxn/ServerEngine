import { useState } from "react";
import { useApiResource } from "../hooks/use-api-resource";
import { useRentals } from "../hooks/use-rentals";
import { Node, Profile, SystemStatus, Template } from "../lib/framing";
import { CreateModal } from "../components/dashboard/create-modal";
import { MyPcsBox } from "../components/dashboard/my-pcs-box";
import { Footer } from "../components/layout/footer";
import { Header } from "../components/layout/header";
import { RecentActivity } from "../components/dashboard/recent-activity";
import { ServerList } from "../components/dashboard/server-list";
import { SpinUpBox } from "../components/dashboard/spin-up-box";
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
  const openModal = () => setIsModalOpen(true);

  return (
    <>
      <Header profile={profile} system={system} activePage="dashboard" onNewRental={openModal} />

      <main id="main" className="bg-texture-main bg-mainbg">
        <div className="site-container py-10">
          <StatsRow
            activeCount={rentals.filter((r) => r.status === "Running").length}
            templateCount={activeTemplates?.length ?? 0}
            nodeCount={nodes?.length ?? 0}
          />

          <div className="mt-12 grid gap-10 md:grid-cols-12">
            <aside className="space-y-10 md:col-span-4">
              <SystemBox system={system} />
              <MyPcsBox nodes={nodes} onUnpaired={(id) => setUnpairedIds((ids) => [...ids, id])} />
              <SpinUpBox onNewRental={openModal} />
              <RecentActivity rentals={rentals.slice(0, 5)} />
            </aside>

            <div className="md:col-span-8">
              <ServerList
                rentals={rentals}
                busyIds={busyIds}
                notice={notice}
                onAction={(id, action) => void runAction(id, action)}
              />
            </div>
          </div>
        </div>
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
