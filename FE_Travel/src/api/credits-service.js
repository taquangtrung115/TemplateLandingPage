export async function loadCredits(signal) {
  const response = await fetch('/travel/credits.json', { signal });
  if (!response.ok) throw new Error('Chưa tải được nguồn ảnh.');
  return response.json();
}
