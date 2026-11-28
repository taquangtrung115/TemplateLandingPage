export const paths = {
  home: '/', tours: '/tours', tour: '/tours/:slug', booking: '/booking', support: '/support',
  credits: '/credits', admin: '/admin', adminSection: '/admin/:section',
};

export const tourPath = slug => paths.tours + '/' + encodeURIComponent(slug);
export const adminPath = section => paths.admin + '/' + encodeURIComponent(section);
export const bookingPath = code => paths.booking + '?code=' + encodeURIComponent(code);
export const withQuery = (path, parameters) => {
  const query = new URLSearchParams(Object.entries(parameters).filter(([, value]) => value != null && value !== ''));
  return query.size ? path + '?' + query : path;
};
