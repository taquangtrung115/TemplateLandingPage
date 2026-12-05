namespace OnePortal.Tests.Quoting.Unit.Infrastructure.Export;

using System.Text;
using FluentAssertions;
using PdfSharp.Pdf;
using PdfSharp.Pdf.Advanced;
using PdfSharp.Pdf.IO;
using OnePortal.Domain.Entities.Quoting;
using OnePortal.Infrastructure.Services.Quoting;
using Xunit;

public class QuotationExportServiceTests
{
    private readonly QuotationHtmlExportService _exportService = new();

    private static QuotationTemplateVersion CreateTestTemplateVersion(string? sellerJson = null)
    {
        var template = QuotationTemplate.Create("TPL-STD", "Mẫu Chuẩn Chuỗi Ăn Vặt", "Mô tả mẫu", true);
        var defaultSeller = sellerJson ?? """
        {
          "companyName": "CHUỖI ĂN VẶT",
          "address": "19 NGÔ VĂN NĂM PHÚ THẠNH TPHCM",
          "taxCode": "0319645690",
          "phone": "0901 234 567",
          "bankAccount": "68681068",
          "bankName": "AB BANK",
          "bankHolder": "CTY TNHH MARVISION"
        }
        """;

        return template.AddNewVersion(
            "BẢNG BÁO GIÁ THƯƠNG MẠI",
            defaultSeller,
            "Lời nói đầu công ty chúng tôi xin cảm ơn Quý khách hàng...",
            "{}",
            "{}",
            "{}",
            null,
            null);
    }

    #region 1. Happy Paths (Đường chạy thuận lợi)

    [Fact]
    public async Task BuildHtmlContent_WhenCustomerIdIsNull_ShouldRenderSalutationQuyKhachHang_AndOmitCustomerBox()
    {
        // Arrange
        var templateVersion = CreateTestTemplateVersion();
        var quotation = Quotation.Create(
            "BG-202611-GENERIC",
            customerId: null,
            customerName: null,
            customerContactPerson: null,
            customerPhone: null,
            customerEmail: null,
            customerAddress: null,
            customerTaxCode: null,
            templateId: Guid.NewGuid(),
            templateVersion: 1,
            issueDate: new DateTime(2026, 11, 8),
            validUntil: new DateTime(2026, 12, 8),
            discountPercent: 0,
            taxPercent: 10,
            notes: "Báo giá áp dụng trên toàn quốc",
            createdByUserId: Guid.NewGuid());

        var items = new List<QuotationItem>
        {
            QuotationItem.Create(quotation.Id, null, "CB-01", "COMBO NGUYÊN BẢN BAO NGON", "Surimi, khoai tây", "GÓI", null, "A/ DÒNG COMBO", 5, 18000, 0, null, 1),
            QuotationItem.Create(quotation.Id, null, "XQ-01", "XIÊN QUE SURIMI HẢI SẢN", "10 que xiên giòn", "10 QUE/GÓI", null, "B/ DÒNG SẢN PHẨM XIÊN QUE", 2, 25000, 0, null, 2)
        };
        quotation.SetItems(items, Guid.NewGuid());

        // Act
        var html = QuotationHtmlExportService.BuildHtmlContent(quotation, templateVersion);
        var htmlBytes = await _exportService.GenerateHtmlAsync(quotation, templateVersion);

        // Assert
        html.Should().NotBeNullOrWhiteSpace();
        htmlBytes.Should().NotBeEmpty();

        // 1. Phải hiển thị lời chào "Kính gửi: QUÝ KHÁCH HÀNG"
        html.Should().Contain("<strong>Kính gửi:</strong> QUÝ KHÁCH HÀNG");

        // 2. Tuyệt đối KHÔNG append khối .customer-box khi không có khách hàng cụ thể
        html.Should().NotContain("<div class=\"customer-box\">");
        html.Should().NotContain("Khách hàng:</strong> —");
        html.Should().NotContain("ĐẠI DIỆN KHÁCH HÀNG").And.NotContain("Ký và ghi rõ họ tên");

        // 3. Hiển thị thông tin thương hiệu Chuỗi Ăn Vặt
        html.Should().Contain("CHUỖI ĂN VẶT");
        html.Should().Contain("19 NGÔ VĂN NĂM PHÚ THẠNH TPHCM");
        html.Should().Contain("0319645690");
    }

    [Fact]
    public void BuildHtmlContent_WhenCustomerIdHasValue_ShouldRenderCustomerBoxWithAllDetails()
    {
        // Arrange
        var templateVersion = CreateTestTemplateVersion();
        var customerId = Guid.NewGuid();
        var quotation = Quotation.Create(
            "BG-202611-CUST",
            customerId: customerId,
            customerName: "CÔNG TY TNHH F&B MINH PHÁT",
            customerContactPerson: "Trần Văn Minh",
            customerPhone: "0908 123 456",
            customerEmail: "minh@minhphat.com",
            customerAddress: "123 Lê Lợi, Phường Bến Nghé, Quận 1, TP.HCM",
            customerTaxCode: "0319888888",
            templateId: Guid.NewGuid(),
            templateVersion: 1,
            issueDate: new DateTime(2026, 11, 8),
            validUntil: null,
            discountPercent: 5,
            taxPercent: 10,
            notes: null,
            createdByUserId: Guid.NewGuid());

        var items = new List<QuotationItem>
        {
            QuotationItem.Create(quotation.Id, null, "CB-01", "COMBO NGUYÊN BẢN", null, "GÓI", null, "A/ DÒNG COMBO", 10, 18000, 0, null, 1)
        };
        quotation.SetItems(items, Guid.NewGuid());

        // Act
        var html = QuotationHtmlExportService.BuildHtmlContent(quotation, templateVersion);

        // Assert
        html.Should().Contain("<strong>Kính gửi:</strong> CÔNG TY TNHH F&amp;B MINH PHÁT");
        html.Should().Contain("<div class=\"customer-box\">");
        html.Should().Contain("Trần Văn Minh");
        html.Should().Contain("0908 123 456");
        html.Should().Contain("minh@minhphat.com");
        html.Should().Contain("123 Lê Lợi, Phường Bến Nghé, Quận 1, TP.HCM");
        html.Should().Contain("0319888888");
    }

    [Fact]
    public async Task GeneratePdfAsync_WhenCustomerIdIsNull_ShouldGenerateValidPdfDocument()
    {
        // Arrange
        var templateVersion = CreateTestTemplateVersion();
        var quotation = Quotation.Create(
            "BG-202611-PDF",
            customerId: null,
            customerName: null,
            customerContactPerson: null,
            customerPhone: null,
            customerEmail: null,
            customerAddress: null,
            customerTaxCode: null,
            templateId: Guid.NewGuid(),
            templateVersion: 1,
            issueDate: DateTime.UtcNow,
            validUntil: null,
            discountPercent: 0,
            taxPercent: 10,
            notes: null,
            createdByUserId: Guid.NewGuid());

        var items = new List<QuotationItem>
        {
            QuotationItem.Create(quotation.Id, null, "CB-01", "Combo Surimi", null, "GÓI", null, "A/ DÒNG COMBO", 2, 18000, 0, null, 1)
        };
        quotation.SetItems(items, Guid.NewGuid());

        // Act
        var pdfBytes = await _exportService.GeneratePdfAsync(quotation, templateVersion);

        // Assert
        pdfBytes.Should().NotBeNull();
        pdfBytes.Length.Should().BeGreaterThan(100);

        var pdfHeader = Encoding.ASCII.GetString(pdfBytes.Take(8).ToArray());
        pdfHeader.Should().StartWith("%PDF-1.4");
    }

    #endregion

    #region 2. Edge Cases (Các trường hợp biên)

    [Theory]
    [InlineData(null, 0)]
    [InlineData("", 0)]
    [InlineData("/api/v1/quoting/product-images/CB-01.png", 1)]
    public async Task Pdf_RespectsRemovedImage_EvenWhenTheProductHasABundledPhoto(string? imageUrl, int expectedImages)
    {
        var quotation = Quotation.Create("BG-IMAGE", null, null, null, null, null, null, null,
            Guid.NewGuid(), 1, DateTime.UtcNow, null, 0, 0, null, Guid.NewGuid());
        quotation.SetItems([QuotationItem.Create(quotation.Id, null, "CB-01", "Sản phẩm", null, "Gói", imageUrl, "Combo", 1, 18000, 0, null, 1)], Guid.NewGuid());
        using var pdf = PdfReader.Open(new MemoryStream(await _exportService.GeneratePdfAsync(quotation, CreateTestTemplateVersion())), PdfDocumentOpenMode.Import);
        var resources = pdf.Pages[0].Resources.Elements.GetDictionary("/XObject");
        var count = resources?.Elements.Values.OfType<PdfReference>().Count(reference => reference.Value is PdfDictionary image && image.Elements.GetName("/Subtype") == "/Image") ?? 0;
        count.Should().Be(expectedImages);
    }

    [Fact]
    public void BuildHtmlContent_WithGroupedItems_ShouldRenderBothGroupHeaders()
    {
        // Arrange
        var templateVersion = CreateTestTemplateVersion();
        var quotation = Quotation.Create(
            "BG-202611-GROUP",
            customerId: null,
            customerName: "QUÝ KHÁCH HÀNG",
            customerContactPerson: null,
            customerPhone: null,
            customerEmail: null,
            customerAddress: null,
            customerTaxCode: null,
            templateId: Guid.NewGuid(),
            templateVersion: 1,
            issueDate: DateTime.UtcNow,
            validUntil: null,
            discountPercent: 0,
            taxPercent: 10,
            notes: null,
            createdByUserId: Guid.NewGuid());

        var items = new List<QuotationItem>
        {
            QuotationItem.Create(quotation.Id, null, "CB-01", "Combo", null, "GÓI", null, "A/ DÒNG COMBO", 1, 18000, 0, null, 1),
            QuotationItem.Create(quotation.Id, null, "XQ-01", "Xiên que", null, "10 QUE/GÓI", null, "B/ DÒNG SẢN PHẨM XIÊN QUE", 1, 25000, 0, null, 2)
        };
        quotation.SetItems(items, Guid.NewGuid());

        // Act
        var html = QuotationHtmlExportService.BuildHtmlContent(quotation, templateVersion);

        // Assert
        html.Should().Contain("<tr class=\"group-row\">");
        html.Should().Contain("A/ DÒNG COMBO");
        html.Should().Contain("B/ DÒNG SẢN PHẨM XIÊN QUE");
    }

    #endregion

    #region 3. Negative / Failure Cases (Trường hợp dữ liệu hỏng & Fallback an toàn)

    [Fact]
    public void BuildHtmlContent_WhenSellerInfoJsonIsMalformed_ShouldGracefullyFallbackToDefaults()
    {
        // Arrange: Chuỗi JSON bán hàng bị lỗi cú pháp
        var templateVersion = CreateTestTemplateVersion("MALFORMED_JSON_{{{");
        var quotation = Quotation.Create(
            "BG-202611-ERR",
            customerId: null,
            customerName: null,
            customerContactPerson: null,
            customerPhone: null,
            customerEmail: null,
            customerAddress: null,
            customerTaxCode: null,
            templateId: Guid.NewGuid(),
            templateVersion: 1,
            issueDate: DateTime.UtcNow,
            validUntil: null,
            discountPercent: 0,
            taxPercent: 10,
            notes: null,
            createdByUserId: Guid.NewGuid());

        // Act: Không ném JsonException mà phải fallback an toàn
        var html = QuotationHtmlExportService.BuildHtmlContent(quotation, templateVersion);

        // Assert
        html.Should().NotBeNullOrWhiteSpace();
        html.Should().Contain("CHUỖI ĂN VẶT");
        html.Should().Contain("19 NGÔ VĂN NĂM PHÚ THẠNH TPHCM");
        html.Should().Contain("0319645690");
    }

    #endregion
    [Fact]
    public async Task Pdf_WithManyVietnameseItems_IsMultipageAndCanBeReadByAStandardPdfReader()
    {
        var quote = Quotation.Create("BG-UNICODE", null, null, null, null, null, null, null, Guid.NewGuid(), 1, DateTime.UtcNow, null, 0, 0, "Địa chỉ và ghi chú tiếng Việt", Guid.NewGuid());
        quote.SetItems(Enumerable.Range(1, 40).Select(index => QuotationItem.Create(quote.Id, null, "CB-01", $"Sản phẩm số {index}", "Tôm tươi cuộn rong biển", "Gói", null, "Dòng sản phẩm", 1.25m, 18000.25m, 0, null, index)), Guid.NewGuid());
        var bytes = await _exportService.GeneratePdfAsync(quote, CreateTestTemplateVersion());
        using var stream = new MemoryStream(bytes);
        using var document = PdfSharp.Pdf.IO.PdfReader.Open(stream, PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import);
        document.PageCount.Should().BeGreaterThan(3);
        document.Info.Title.Should().Contain("BG-UNICODE");
        bytes.Length.Should().BeGreaterThan(20000);
        var originalTotal = quote.TotalAmount;
        var snapshot = quote.CreateExportSnapshot(8);
        snapshot.TotalAmount.Should().Be(decimal.Round(originalTotal * 1.08m, 2, MidpointRounding.AwayFromZero));
        quote.TaxPercent.Should().Be(0);
        quote.TotalAmount.Should().Be(originalTotal);
        var html = QuotationHtmlExportService.BuildHtmlContent(quote, CreateTestTemplateVersion());
        html.Should().Contain("Sản phẩm số 40").And.NotContain("Thuế VAT (").And.NotContain("Hiệu lực báo giá:").And.NotContain("30 ngày kể từ ngày lập");
    }
    [Fact]
    public async Task Pdf_NormalizesDecomposedVietnameseToTheSameGlyphsAsComposedText()
    {
        var version = CreateTestTemplateVersion();
        var quote = Quotation.Create("BG-NORMALIZE", null, null, null, null, null, null, null, Guid.NewGuid(), 1, DateTime.UtcNow, null, 0, 0, null, Guid.NewGuid());
        var text = "Ắ Ằ Ẳ Ẵ Ặ Ế Ề Ể Ễ Ệ Ớ Ờ Ở Ỡ Ợ Ứ Ừ Ử Ữ Ự Đặng Nguyễn";
        quote.SetItems(new[] { QuotationItem.Create(quote.Id, null, null, text, text, "Gói", null, null, 1, 18000, 0, null, 1) }, Guid.NewGuid());
        var composed = await _exportService.GeneratePdfAsync(quote, version);
        quote.SetItems(new[] { QuotationItem.Create(quote.Id, null, null, text.Normalize(NormalizationForm.FormD), text.Normalize(NormalizationForm.FormD), "Gói", null, null, 1, 18000, 0, null, 1) }, Guid.NewGuid());
        var decomposed = await _exportService.GeneratePdfAsync(quote, version);
        using var first = PdfSharp.Pdf.IO.PdfReader.Open(new MemoryStream(composed), PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import);
        using var second = PdfSharp.Pdf.IO.PdfReader.Open(new MemoryStream(decomposed), PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import);
        first.Pages[0].Contents.CreateSingleContent().Stream.UnfilteredValue.Should().Equal(second.Pages[0].Contents.CreateSingleContent().Stream.UnfilteredValue);
    }

    [Theory]
    [InlineData("/api/v1/quoting/product-images/CB-01.png")]
    [InlineData("https://api.example.test/api/v1/quoting/product-images/CB-01.png")]
    public void Html_EmbedsSourceImageBytesInsteadOfDependingOnApiOrigin(string imageUrl)
    {
        var quote = Quotation.Create("BG-IMAGE", null, null, null, null, null, null, null, Guid.NewGuid(), 1, DateTime.UtcNow, null, 0, 0, null, Guid.NewGuid());
        quote.SetItems(new[] { QuotationItem.Create(quote.Id, null, "CB-01", "Combo", null, "Gói", imageUrl, null, 1, 18000, 0, null, 1) }, Guid.NewGuid());
        var html = QuotationHtmlExportService.BuildHtmlContent(quote, CreateTestTemplateVersion());
        html.Should().Contain("src=\"data:image/png;base64,").And.NotContain("src=\"/api/").And.NotContain("src=\"https://api.example.test");
    }
    [Theory]
    [InlineData("CB-01", "CB-02")]
    [InlineData("CB-02", "CB-03")]
    [InlineData("CB-03", "CB-04")]
    [InlineData("CB-04", "CB-05")]
    [InlineData("CB-05", "CB-06")]
    [InlineData("CB-06", "XQ-01")]
    [InlineData("XQ-01", "XQ-02")]
    [InlineData("XQ-02", "XQ-03")]
    [InlineData("XQ-03", "XQ-04")]
    [InlineData("XQ-04", "XQ-05")]
    [InlineData("XQ-05", "CB-01")]
    [InlineData("CUSTOM-SKU", "CB-02")]
    public async Task PdfAndHtml_UseTheSnapshottedImageUrl_RegardlessOfProductCode(string productCode, string photoCode)
    {
        var version = CreateTestTemplateVersion();
        var quote = Quotation.Create("BG-PHOTO-SOURCE", null, null, null, null, null, null, null,
            Guid.NewGuid(), 1, DateTime.UtcNow, null, 0, 0, null, Guid.NewGuid());
        var url = $"/api/v1/quoting/product-images/{photoCode}.png";
        quote.SetItems([QuotationItem.Create(quote.Id, null, productCode, "Sản phẩm", null, "Gói", url, null, 1, 18000, 0, null, 1)], Guid.NewGuid());
        var html = QuotationHtmlExportService.BuildHtmlContent(quote, version);
        using var expectedSource = typeof(QuotationHtmlExportService).Assembly.GetManifestResourceStream($"OnePortal.Infrastructure.Assets.Products.{photoCode}.png")!;
        using var sourceBytes = new MemoryStream(); await expectedSource.CopyToAsync(sourceBytes);
        html.Should().Contain("data:image/png;base64," + Convert.ToBase64String(sourceBytes.ToArray()));
        using var actual = PdfReader.Open(new MemoryStream(await _exportService.GeneratePdfAsync(quote, version)), PdfDocumentOpenMode.Import);
        quote.SetItems([QuotationItem.Create(quote.Id, null, photoCode, "Sản phẩm", null, "Gói", url, null, 1, 18000, 0, null, 1)], Guid.NewGuid());
        using var reference = PdfReader.Open(new MemoryStream(await _exportService.GeneratePdfAsync(quote, version)), PdfDocumentOpenMode.Import);
        static List<PdfDictionary> Images(PdfDocument document) => document.Pages[0].Resources.Elements.GetDictionary("/XObject")!
            .Elements.Values.OfType<PdfReference>().Select(reference => reference.Value).OfType<PdfDictionary>()
            .Where(image => image.Elements.GetName("/Subtype") == "/Image").ToList();
        var actualImages = Images(actual); var expectedImages = Images(reference);
        actualImages.Should().HaveCount(expectedImages.Count).And.NotBeEmpty();
        for (var index = 0; index < actualImages.Count; index++)
            actualImages[index].Stream.UnfilteredValue.Should().Equal(expectedImages[index].Stream.UnfilteredValue);
    }

    #region Shared HTML and PDF table contract
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, false)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(true, true, true)]
    public async Task Pdf_DrawsTheSameSeparateColumnsInTheSameOrderAsHtml(bool quantity, bool discount, bool total)
    {
        var quote = Quotation.Create("BG-COLUMNS", null, null, null, null, null, null, null,
            Guid.NewGuid(), 1, new DateTime(2026, 11, 15), null, 0, 0, null, Guid.NewGuid());
        quote.SetDisplayOptions(discount, quantity, false, total);
        quote.SetItems([QuotationItem.Create(quote.Id, null, "TEST", "Sản phẩm kiểm tra", "Quy cách riêng", "10 CUỘN/GÓI", null, null, 2, 18000, 5, null, 1)], Guid.NewGuid());
        var version = CreateTestTemplateVersion();
        var html = QuotationHtmlExportService.BuildHtmlContent(quote, version);
        var headers = System.Text.RegularExpressions.Regex.Matches(html, "<th>(.*?)</th>").Select(match => match.Groups[1].Value).ToArray();
        var expected = new List<string> { "STT", "Tên sản phẩm / Quy cách", "ĐVT" };
        if (quantity) expected.Add("Số lượng");
        expected.Add("Đơn giá (VNĐ)");
        if (discount) expected.Add("CK (%)");
        if (total) expected.Add("Thành tiền (VNĐ)");
        expected.Add("Hình ảnh");
        headers.Should().Equal(expected);
        var text = string.Join(" ", QuotationPdfText.Read(await _exportService.GeneratePdfAsync(quote, version)));
        var cursor = text.IndexOf("STT", StringComparison.Ordinal);
        cursor.Should().BeGreaterThanOrEqualTo(0);
        foreach (var heading in expected)
        {
            var index = text.IndexOf(heading, cursor, StringComparison.Ordinal);
            index.Should().BeGreaterThanOrEqualTo(cursor, $"PDF must draw HTML column '{heading}' in table order");
            cursor = index + heading.Length;
        }
        text.Should().NotContain("Sản phẩm / ĐVT");
        if (!quantity) text.Should().NotContain("Số lượng");
        if (!discount) text.Should().NotContain("CK (%)");
        if (!total) text.Should().NotContain("Thành tiền (VNĐ)");
        text.Should().Contain("10 CUỘN/GÓI");
    }

    [Fact]
    public async Task Pdf_LongUnitValuesWrapInTheirOwnColumnAndContinueAcrossPages()
    {
        var quote = Quotation.Create("BG-LONG-UNIT", null, null, null, null, null, null, null,
            Guid.NewGuid(), 1, DateTime.UtcNow, null, 0, 0, null, Guid.NewGuid());
        quote.SetDisplayOptions(false, false, false, false);
        var unit = new string('W', 800);
        quote.SetItems([QuotationItem.Create(quote.Id, null, "TEST", "Sản phẩm", "Mô tả", unit, null, null, 1, 18000, 0, null, 1)], Guid.NewGuid());
        var bytes = await _exportService.GeneratePdfAsync(quote, CreateTestTemplateVersion());
        using var document = PdfReader.Open(new MemoryStream(bytes), PdfDocumentOpenMode.Import);
        document.PageCount.Should().BeGreaterThan(1);
        var text = QuotationPdfText.Read(bytes);
        text.Where(value => value.Length > 0 && value.All(character => character == 'W')).Sum(value => value.Length).Should().Be(unit.Length);
        text.Count(value => value == "ĐVT").Should().Be(document.PageCount);
    }
    #endregion

}
