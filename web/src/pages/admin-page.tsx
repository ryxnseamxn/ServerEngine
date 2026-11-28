import { useApiResource } from "../hooks/use-api-resource";
import { Profile, SystemStatus } from "../lib/framing";
import { Footer } from "../components/layout/footer";
import { Header } from "../components/layout/header";
import { NodeAdmin } from "../components/admin/node-admin";
import { TemplateAdmin } from "../components/admin/template-admin";

export function AdminPage({ profile }: { profile: Profile }) {
  const system = useApiResource<SystemStatus>("/api/system");

  return (
    <>
      <Header profile={profile} system={system} activePage="admin" />
      <main id="main" className="bg-texture-main bg-mainbg">
        <div className="site-container py-10">
          <TemplateAdmin />
          <NodeAdmin />
        </div>
      </main>
      <Footer />
    </>
  );
}
