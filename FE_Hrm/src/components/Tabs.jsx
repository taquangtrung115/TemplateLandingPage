import { useId, useRef } from 'react';

export default function Tabs({ options, value, onChange, label, children }) {
  const id = useId();
  const refs = useRef([]);
  const active = options.findIndex(option => option[0] === value);

  function move(event, index) {
    const next = { ArrowRight: (index + 1) % options.length, ArrowLeft: (index + options.length - 1) % options.length, Home: 0, End: options.length - 1 }[event.key];
    if (next === undefined) return;
    event.preventDefault();
    onChange(options[next][0]);
    refs.current[next]?.focus();
    refs.current[next]?.scrollIntoView?.({ block: 'nearest', inline: 'nearest' });
  }

  return <>
    <div className="tabs" role="tablist" aria-label={label}>{options.map(([key, title], index) =>
      <button type="button" key={key} ref={element => { refs.current[index] = element; }} id={id + '-tab-' + index}
        role="tab" aria-selected={value === key} aria-controls={id + '-panel-' + index} tabIndex={value === key ? 0 : -1}
        onKeyDown={event => move(event, index)} onClick={event => { onChange(key); event.currentTarget.scrollIntoView?.({ block: 'nearest', inline: 'nearest' }); }}>{title}</button>)}
    </div>
    <div id={id + '-panel-' + active} aria-labelledby={id + '-tab-' + active} role="tabpanel">{children}</div>
  </>;
}
