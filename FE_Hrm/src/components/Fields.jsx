import { useEffect, useId, useRef, useState } from 'react';
import DialogModal from './DialogModal';
import EmployeeTagPicker from './EmployeeTagPicker';

export function Field({ field, values, onChange }) {
  const { key, label, type = 'text', options, optional, hint, ...settings } = field;
  const id = useId();
  const [invalid, setInvalid] = useState(false);
  const [message, setMessage] = useState('');
  const interacted = useRef(false);
  const current = values[key] ?? '';

  function changed(event) {
    const { checked, value } = event.currentTarget;
    const next = type === 'checkbox' ? checked : type === 'number' ? value === '' ? null : Number(value)
      : (type === 'select' && value === '' || optional && value === '') ? null : value;
    onChange(key, next);
    if (interacted.current) validate(event.currentTarget);
  }

  function validate(control) {
    interacted.current = true;
    const isInvalid = !control.validity.valid;
    setInvalid(isInvalid);
    setMessage(isInvalid ? control.validationMessage : '');
  }

  const props = { id, required: !optional && type !== 'checkbox', ...settings,
    onChange: changed, onBlur: event => validate(event.currentTarget), onInvalid: event => validate(event.currentTarget),
    'aria-invalid': invalid || undefined, 'aria-describedby': invalid ? id + '-error' : hint ? id + '-hint' : undefined };
  if (type === 'checkbox') return <label className="check-field"><input {...props} type="checkbox" checked={Boolean(current)} />{label}</label>;
  return <div className={'field' + (type === 'textarea' ? ' wide' : '')}>
    <label htmlFor={id}>{label}{props.required && <span aria-hidden="true"> *</span>}</label>
    {hint && <small id={id + '-hint'}>{hint}</small>}
    {type === 'employee' ? <EmployeeTagPicker id={id} label={label} employees={options} value={current}
      required={!optional} onChange={value => onChange(key, value)} />
      : type === 'select' ? <select {...props} value={current}><option value="">{optional ? '—' : 'Chọn ' + label.toLocaleLowerCase('vi')}</option>
      {(options || []).map(([value, title]) => <option key={value} value={value}>{title}</option>)}</select>
      : type === 'textarea' ? <textarea {...props} value={current} />
        : <input {...props} type={type} value={current} />}
    {invalid && <small className="field-error" id={id + '-error'}>{message}</small>}
  </div>;
}

export function useAction(onSuccess) {
  const operation = useRef(null);
  const [pending, setPending] = useState(false);
  const [error, setError] = useState('');
  useEffect(() => () => { operation.current?.abort(); operation.current = null; }, []);
  async function run(save) {
    if (operation.current) return;
    const controller = new AbortController();
    operation.current = controller;
    setError('');
    setPending(true);
    try {
      const value = await save(controller.signal);
      if (!controller.signal.aborted) onSuccess?.(value);
    } catch (failure) {
      if (!controller.signal.aborted && failure.name !== 'AbortError') setError(failure.message);
    } finally {
      if (operation.current === controller) {
        operation.current = null;
        setPending(false);
      }
    }
  }
  return { run, pending, error };
}

export function Editor({ title, fields, initial = {}, onSave, onClose, onDone, drawer = true, submit = 'Lưu', children }) {
  const [values, setValues] = useState(initial);
  const setField = (key, value) => setValues(current => ({ ...current, [key]: value }));
  const action = useAction(value => { onDone?.(value); onClose(); });
  return <DialogModal title={title} drawer={drawer} onClose={() => { if (!action.pending) onClose(); }}>
    <form onSubmit={event => { event.preventDefault(); void action.run(signal => onSave(values, signal)); }}>
      <div className="form-grid">{(typeof fields === 'function' ? fields(values) : fields).map(field =>
        <Field key={field.key} field={field} values={values} onChange={setField} />)}</div>
      {typeof children === 'function' ? children(setField) : children}
      {action.error && <p className="error" role="alert">{action.error}</p>}
      <div className="action-row">
        <button type="button" className="button" onClick={onClose} disabled={action.pending}>Hủy</button>
        <button className="button primary" disabled={action.pending}>{action.pending ? 'Đang xử lý…' : submit}</button>
      </div>
    </form>
  </DialogModal>;
}

export const employeePicker = (key, label, options, optional = false) => ({ key, label, type: 'employee', options, optional });
export const select = (key, label, options, optional = false) => ({ key, label, type: 'select', options, optional });
export const text = (key, label, optional = false, settings = {}) => ({ key, label, optional, maxLength: 160, ...settings });
export const numeric = (key, label, min = 0, max = 1000000000000, step = 1, optional = false) => ({ key, label, type: 'number', min, max, step, optional });
export const date = (key, label, optional = false) => ({ key, label, type: 'date', min: '1900-01-01', max: '2100-12-31', optional });
export const area = (key, label, optional = false, maxLength = 1000) => ({ key, label, optional, maxLength, type: 'textarea', rows: 4 });
export const check = (key, label) => ({ key, label, type: 'checkbox' });
export const optionsFor = (items, label = 'name', value = 'id') => (items || []).map(item => [item[value], item[label]]);
export const optionsOf = dictionary => Object.entries(dictionary);
