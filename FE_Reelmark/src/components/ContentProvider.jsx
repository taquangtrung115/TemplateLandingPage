import { createContext, useContext, useEffect, useState } from "react";
import { reelmarkService } from "../services/reelmark-service.js";

const initial = { partners: [], contactChannels: null, loading: false, error: "" };
export const ContentContext = createContext(initial);
export const useContent = () => useContext(ContentContext);

export function ContentProvider({ children }) {
  const [content, setContent] = useState({ ...initial, loading: true });

  useEffect(() => {
    const controller = new AbortController();
    reelmarkService.content(controller.signal).then(value => {
      if (!controller.signal.aborted) publishPreview(value);
    }).catch(() => {
      if (!controller.signal.aborted) setContent({ ...initial, error: "Chưa tải được nội dung. Vui lòng tải lại trang." });
    });
    return () => controller.abort();
  }, []);

  function publishPreview(value) {
    setContent({ partners: value.partners, contactChannels: value.contactChannels ?? null, loading: false, error: "" });
  }

  return <ContentContext.Provider value={{ ...content, publishPreview }}>{children}</ContentContext.Provider>;
}
