import { CalendarDays, MapPin, Search, UsersRound } from 'lucide-react';

export default function TravelSearch({ defaults = {}, onSearch, expanded = false }) {
  function handleSubmit(event) {
    event.preventDefault();
    const values = Object.fromEntries(new FormData(event.currentTarget));
    onSearch(values);
  }
  return <form className="travel-search" onSubmit={handleSubmit} role="search">
    <label><span><MapPin aria-hidden="true" /> Điểm đến</span>
      <input name="search" type="search" maxLength="100" defaultValue={defaults.search} placeholder="Bạn muốn đi đâu?" /></label>
    <label><span><CalendarDays aria-hidden="true" /> Khởi hành từ</span>
      <input type="date" name="from" defaultValue={defaults.from} /></label>
    <label><span>Đến ngày</span><input type="date" name="to" defaultValue={defaults.to} /></label>
    <label><span><UsersRound aria-hidden="true" /> Số khách</span>
      <input type="number" name="guests" min="1" max="50" required defaultValue={defaults.guests || '1'} /></label>
    {expanded && <>
      <label><span>Khu vực</span><select name="region" defaultValue={defaults.region || ''}><option value="">Tất cả</option><option value="domestic">Việt Nam</option><option value="international">Quốc tế</option></select></label>
      <label><span>Loại tour</span><select name="mode" defaultValue={defaults.mode || ''}><option value="">Tất cả</option><option value="Group">Tour ghép</option><option value="Private">Tour riêng</option></select></label>
    </>}
    <button className="action" type="submit"><Search size={17} aria-hidden="true" /> Tìm tour</button>
  </form>;
}
