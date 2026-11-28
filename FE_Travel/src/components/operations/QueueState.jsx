export function QueueState({ state }) {
  if (state.loading) return <p role="status">Đang tải…</p>;
  if (state.error) return <p className="notice" role="alert">{state.error}</p>;
  if (state.data?.length === 0) return <p className="muted">Chưa có bản ghi.</p>;
  return null;
}

export function QueuePager({ state }) {
  if (state.page === 1 && !state.canNext) return null;
  return <nav className="pager" aria-label="Phân trang">
    <button className="subtle" disabled={state.page <= 1} onClick={() => state.setPage(state.page - 1)}>Trang trước</button>
    <span>Trang {state.page}</span>
    <button className="subtle" disabled={!state.canNext} onClick={() => state.setPage(state.page + 1)}>Trang sau</button>
  </nav>;
}
