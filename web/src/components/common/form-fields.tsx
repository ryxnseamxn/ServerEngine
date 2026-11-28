type FieldProps = {
  id: string;
  label: string;
  value: string;
  onChange: (value: string) => void;
  hint?: string;
};

export function TextField({ id, label, value, onChange, hint, type = "text" }: FieldProps & { type?: "text" | "number" }) {
  return (
    <div className="field">
      <label htmlFor={id}>{label}</label>
      <input id={id} type={type} value={value} onChange={(e) => onChange(e.target.value)} />
      {hint ? <span className="hint">{hint}</span> : null}
    </div>
  );
}

export function TextAreaField({ id, label, value, onChange, hint }: FieldProps) {
  return (
    <div className="field">
      <label htmlFor={id}>{label}</label>
      <textarea id={id} rows={4} value={value} onChange={(e) => onChange(e.target.value)} />
      {hint ? <span className="hint">{hint}</span> : null}
    </div>
  );
}

export function CheckboxField({
  id,
  label,
  checked,
  onChange,
}: {
  id: string;
  label: string;
  checked: boolean;
  onChange: (checked: boolean) => void;
}) {
  return (
    <div className="field flex items-center gap-2">
      <input id={id} type="checkbox" className="!w-auto" checked={checked} onChange={(e) => onChange(e.target.checked)} />
      <label htmlFor={id} className="!mb-0">{label}</label>
    </div>
  );
}
