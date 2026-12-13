import axiosInstance from './axios';

const readSuccessfulValue = (data) => {
  if (data?.isSuccess === false || data?.IsSuccess === false) {
    throw new Error('The interaction request was rejected.');
  }
  return data?.value ?? data?.Value ?? data;
};

export const interactionApi = {
  submitRsvp: async (rsvpData) => {
    const response = await axiosInstance.post('/rsvp', rsvpData);
    return readSuccessfulValue(response.data);
  },

  getRsvps: async (customizationId, options = {}) => {
    const response = await axiosInstance.get(`/rsvp/${customizationId}`, {
      params: {
        versionId: options.versionId,
        page: options.page ?? 1,
        pageSize: options.pageSize ?? 20,
        search: options.search,
        arrival: options.arrival,
      },
      signal: options.signal,
    });
    return readSuccessfulValue(response.data);
  },

  setRsvpArrival: async (customizationId, versionId, entryId, data) => {
    const path = '/rsvp/' + encodeURIComponent(customizationId) + '/versions/' + encodeURIComponent(versionId) +
      '/entries/' + encodeURIComponent(entryId) + '/arrival';
    return readSuccessfulValue((await axiosInstance.put(path, data)).data);
  },

  submitGuestbook: async (guestbookData) => {
    const response = await axiosInstance.post('/guestbook', guestbookData);
    return readSuccessfulValue(response.data);
  },

  setGuestbookVisibility: async (customizationId, versionId, entryId, hidden) => {
    const path = `/guestbook/${customizationId}/versions/${versionId}/entries/${entryId}/visibility`;
    return readSuccessfulValue((await axiosInstance.put(path, { hidden })).data);
  },

  getGuestbook: async (customizationId, options = {}) => {
    const response = await axiosInstance.get(`/guestbook/${customizationId}`, {
      params: {
        versionId: options.versionId,
        page: options.page ?? 1,
        pageSize: options.pageSize ?? 20,
      },
    });
    return readSuccessfulValue(response.data);
  },
};

export default interactionApi;
