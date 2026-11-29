import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { ArrowLeft, RefreshCw, Search } from 'lucide-react';
import { interactionApi } from '../api/interactionApi';
import LoadingSpinner from '../components/LoadingSpinner';

const pageSize = 25;
const buttonStyle = 'inline-flex items-center justify-center gap-2 rounded-lg border px-3 py-2 text-sm font-semibold disabled:opacity-50';
const localDate = new Intl.DateTimeFormat('vi-VN', { dateStyle: 'medium', timeStyle: 'short', timeZone: 'Asia/Ho_Chi_Minh' });

export default function RsvpGuestsPage() {
  const { customizationId, versionId } = useParams();
  const [search, setSearch] = useState('');
  const [arrival, setArrival] = useState('');
  const [page, setPage] = useState(1);
  const [revision, setRevision] = useState(0);
  const [result, setResult] = useState(null);
  const [error, setError] = useState('');
  const [changeError, setChangeError] = useState('');
  const [pending, setPending] = useState(null);
  const [feedback, setFeedback] = useState('');

  function refresh() { setRevision(value => value + 1); }
  useEffect(() => {
    const controller = new AbortController();
    setResult(null);
    setError('');
    interactionApi.getRsvps(customizationId, { versionId, search: search || undefined, arrival: arrival || undefined,
      page, pageSize, signal: controller.signal }).then(data => {
      if (!controller.signal.aborted) setResult(data);
    }).catch(failure => {
      if (!controller.signal.aborted) setError(failure.response?.data?.error?.message || 'Không thể tải danh sách khách.');
    });
    return () => controller.abort();
  }, [customizationId, versionId, search, arrival, page, revision]);

  async function setArrivalState(guest, checkedIn) {
    if (pending) return;
    setPending(guest.id);
    setFeedback('');
    setChangeError('');
    try {
      await interactionApi.setRsvpArrival(customizationId, versionId, guest.id,
        { checkedIn, expectedCheckedInAt: guest.checkedInAtUtc ?? null });
      setFeedback(checkedIn ? 'Đã check-in ' + guest.guestName : 'Đã hủy check-in ' + guest.guestName);
      refresh();
    } catch (failure) {
      setChangeError(failure.response?.data?.error?.message || 'Không lưu được check-in.');
      if (failure.response?.status === 409) refresh();
    } finally {
      setPending(null);
    }
  }

  return <section className="mx-auto max-w-5xl px-4 py-10 text-gray-900">
    <Link to="/my-sites" className="inline-flex items-center gap-2 text-sm font-semibold text-rose-700"><ArrowLeft size={16} />Trang của tôi</Link>
    <header className="my-5 flex flex-wrap items-end justify-between gap-3">
      <div><h1 className="text-2xl font-bold">Khách tham dự</h1>
        {result && <p className="mt-1 text-sm text-gray-600" role="status">{result.checkedInGuests} / {result.expectedGuests} khách đã check-in theo số người trong RSVP</p>}</div>
      <button type="button" className={buttonStyle} onClick={refresh}><RefreshCw size={16} />Cập nhật</button>
    </header>
    <form className="mb-4 flex flex-wrap items-end gap-3 rounded-xl border bg-white p-4" onSubmit={event => {
      event.preventDefault();
      setSearch(String(new FormData(event.currentTarget).get('search')).trim());
      setPage(1);
    }}>
      <label className="grid grow gap-1 text-sm font-semibold">Tìm khách
        <input className="w-full rounded-lg border border-gray-300 px-3 py-2 font-normal" type="search" name="search" maxLength={150} placeholder="Tên, email hoặc số điện thoại" />
      </label>
      <label className="grid gap-1 text-sm font-semibold">Tình trạng
        <select className="rounded-lg border border-gray-300 px-3 py-2 font-normal" value={arrival}
          onChange={event => { setArrival(event.target.value); setPage(1); }}>
          <option value="">Tất cả phản hồi</option><option value="Expected">Chưa đến</option><option value="CheckedIn">Đã đến</option>
        </select>
      </label>
      <button className={buttonStyle} type="submit"><Search size={16} />Tìm</button>
    </form>
    {feedback && <p role="status" className="my-3 text-sm text-emerald-700">{feedback}</p>}
    {(error || changeError) && <p role="alert" className="my-3 text-sm text-rose-700">{error || changeError}</p>}
    {!result && !error && <LoadingSpinner size="sm" message="Đang tải khách tham dự…" />}
    {result && <>
      {result.data.length === 0 && <p className="rounded-xl border bg-white p-4 text-sm">Chưa có khách khớp bộ lọc.</p>}
      <ul className="divide-y overflow-hidden rounded-xl border bg-white">
        {result.data.map(guest => <li className="flex flex-wrap items-center justify-between gap-3 px-4 py-3" key={guest.id}>
          <div className="min-w-0">
            <h2 className="break-words font-semibold">{guest.guestName}</h2>
            <p className="break-words text-sm text-gray-600">{[guest.email, guest.phone].filter(Boolean).join(' · ')}</p>
            {guest.attendingStatus === 'attending' ? <p className="text-sm text-gray-700">
              {guest.numberOfGuests} khách · {guest.checkedInAtUtc ? 'Đã đến ' + localDate.format(new Date(guest.checkedInAtUtc)) : 'Chưa đến'}
            </p> : <p className="text-sm text-gray-600">Không tham dự</p>}
          </div>
          {guest.attendingStatus === 'attending' && <button type="button" className={buttonStyle + (guest.checkedInAtUtc ? '' : ' border-rose-700 bg-rose-700 text-white')}
            disabled={pending !== null} onClick={() => void setArrivalState(guest, !guest.checkedInAtUtc)}>
            {guest.checkedInAtUtc ? 'Hủy check-in' : 'Check-in'}
          </button>}
        </li>)}
      </ul>
      {(page > 1 || page * pageSize < result.total) && <nav className="mt-4 flex items-center gap-3" aria-label="Trang danh sách khách">
        <button className={buttonStyle} type="button" disabled={page === 1} onClick={() => setPage(value => value - 1)}>Trước</button>
        <span className="text-sm">Trang {page}</span>
        <button className={buttonStyle} type="button" disabled={page * pageSize >= result.total} onClick={() => setPage(value => value + 1)}>Sau</button>
      </nav>}
    </>}
  </section>;
}
