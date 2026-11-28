import { itineraryDate, timelineDays } from '../utils/presentation.js';

export default function Timeline({ stops, start, timeZone }) {
  return <div className="timeline">
    {timelineDays(stops).map(([day, items]) => <section className="timeline-day" key={day}>
      <h3>Ngày {day}{start && ' · ' + itineraryDate(start, timeZone, day)}</h3>
      <ol>{items.map((stop, index) => <li key={day + ':' + index}>
        <time>{stop.time}</time><div><strong>{stop.title}</strong>{stop.description && <p>{stop.description}</p>}</div>
      </li>)}</ol>
    </section>)}
  </div>;
}
