import { useSearchParams } from "react-router-dom";
import { useCatalog } from "../components/CatalogProvider.jsx";
import { useContent } from "../components/ContentProvider.jsx";
import ContactForm from "../components/ContactForm.jsx";
import Icon from "../components/Icon.jsx";
import ZaloQrImage from "../components/ZaloQrImage.jsx";
import { inquiryContext, publicContactUrl } from "../utilities/core.js";
import { usePageMeta } from "../hooks/usePageMeta.js";

const ContactPage = () => {
  usePageMeta("Liên hệ TVS");
  const [params] = useSearchParams();
  const { products } = useCatalog();
  const { contactChannels } = useContent();
  const zaloUrl = publicContactUrl(contactChannels?.zaloUrl);
  const zaloQr = publicContactUrl(contactChannels?.zaloQrImageUrl);
  const facebookUrl = publicContactUrl(contactChannels?.facebookUrl);
  const context = inquiryContext(
    params,
    products.map((product) => product.slug),
  );
  return (
    <section className="contact-layout">
      <div className="contact-info" data-enter>
        <h1>Liên hệ TVS</h1>
        <p>Gửi câu hỏi về sản phẩm hoặc tìm hiểu mô hình nhượng quyền TVS Fast Food.</p>
        <div className="contact-lines">
          <div className="contact-line">
            <Icon name="phone" />
            <div>
              <small>Tư vấn sản phẩm Tân Việt Sin</small>
              <a href="tel:1900636959">1900 636 959</a>
            </div>
          </div>
          <div className="contact-line">
            <Icon name="mail" />
            <div>
              <small>Chăm sóc khách hàng</small>
              <a href="mailto:info@tanvietsin.com">info@tanvietsin.com</a>
            </div>
          </div>
          <div className="contact-line">
            <Icon name="phone" />
            <div>
              <small>Tư vấn nhượng quyền TVS Fast Food</small>
              <a href="tel:0903090090">0903 090 090</a>
              <br />
              <a className="secondary-email" href="mailto:bod@tvsfastfood.com">
                bod@tvsfastfood.com
              </a>
            </div>
          </div>
          <div className="contact-line">
            <Icon name="pin" />
            <div>
              <small>Trụ sở Tân Việt Sin Foods</small>
              <p>
                Số 01–13, Khu thương mại, dịch vụ và văn phòng, Chung cư Phương
                Việt (The Pegasuite), 1002 Tạ Quang Bửu, phường Bình Đông, Thành
                phố Hồ Chí Minh.
              </p>
            </div>
          </div>
        </div>
        {(zaloUrl || zaloQr || facebookUrl) && <div className="contact-channels">
          {zaloQr && <ZaloQrImage key={zaloQr} src={zaloQr} />}
          {(zaloUrl || facebookUrl) && <div className="contact-channel-links">
            {zaloUrl && <a className="pill pill--outline" href={zaloUrl} target="_blank" rel="noopener noreferrer">
              Nhắn qua Zalo <Icon name="external" />
            </a>}
            {facebookUrl && <a className="pill pill--outline" href={facebookUrl} target="_blank" rel="noopener noreferrer">
              Xem trang Facebook <Icon name="external" />
            </a>}
          </div>}
        </div>}
      </div>
      <div data-enter>
        <ContactForm context={context} />
      </div>
    </section>
  );
};
export default ContactPage;
