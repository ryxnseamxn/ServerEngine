import { useState } from "react";
import { TemplateDraft } from "../../lib/catalog-drafts";
import { CheckboxField, TextAreaField, TextField } from "../common/form-fields";
import { EditorActions } from "../common/editor-actions";

export function TemplateForm({
  initial,
  submitLabel,
  onSubmit,
  onCancel,
}: {
  initial: TemplateDraft;
  submitLabel: string;
  onSubmit: (draft: TemplateDraft) => Promise<void>;
  onCancel: () => void;
}) {
  const [draft, setDraft] = useState(initial);
  const set = (field: keyof TemplateDraft) => (value: string) => setDraft({ ...draft, [field]: value });

  return (
    <div className="grid gap-x-6 md:grid-cols-2">
      <TextField id="tpl-name" label="Name" value={draft.name} onChange={set("name")} />
      <TextField id="tpl-game" label="Game" value={draft.game} onChange={set("game")} />
      <TextField id="tpl-egg" label="Pelican egg ID" type="number" value={draft.pelicanEggId} onChange={set("pelicanEggId")} />
      <TextField id="tpl-image" label="Docker image" value={draft.dockerImage} onChange={set("dockerImage")} />
      <TextField id="tpl-memory" label="Memory (MB)" type="number" value={draft.memoryMB} onChange={set("memoryMB")} />
      <TextField id="tpl-disk" label="Disk (MB)" type="number" value={draft.diskMB} onChange={set("diskMB")} />
      <TextField id="tpl-cpu" label="CPU (%)" type="number" value={draft.cpuPercent} onChange={set("cpuPercent")}
        hint="100 = one full core." />
      <TextField id="tpl-startup" label="Startup command" value={draft.startup} onChange={set("startup")}
        hint="Blank uses the egg's default. For Paper/Spigot with the EULA box ticked, add -Dcom.mojang.eula.agree=true." />
      <div className="md:col-span-2">
        <TextAreaField id="tpl-env" label="Environment" value={draft.env} onChange={set("env")}
          hint="One KEY=value per line; must cover the egg's required variables." />
        <CheckboxField id="tpl-active" label="Active (offered to renters)" checked={draft.isActive}
          onChange={(isActive) => setDraft({ ...draft, isActive })} />
        <CheckboxField id="tpl-eula" label="Renters must accept the Minecraft EULA" checked={draft.requiresEula}
          onChange={(requiresEula) => setDraft({ ...draft, requiresEula })} />
      </div>
      <div className="md:col-span-2">
        <EditorActions submitLabel={submitLabel} onSubmit={() => onSubmit(draft)} onCancel={onCancel} />
      </div>
    </div>
  );
}
