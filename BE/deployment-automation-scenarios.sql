CREATE OR REPLACE FUNCTION automation.run_scenario(job text, tenant uuid, work_day date, amount integer)
RETURNS integer LANGUAGE plpgsql SET search_path=pg_catalog AS $$
DECLARE affected integer; author uuid; token text:=to_char(work_day,'YYYYMMDD');
BEGIN
    SELECT w."UserId" INTO author FROM platform."TenantWorkspaceMemberships" w JOIN public."Users" u ON u."Id"=w."UserId"
    WHERE w."TenantId"=tenant AND u."IsActive" ORDER BY CASE w."Role" WHEN 'Owner' THEN 0 WHEN 'Admin' THEN 1 ELSE 2 END,w."Id" LIMIT 1;
    CASE job
    WHEN 'quoting-customers' THEN
      INSERT INTO quo."Customers" ("Id","TenantId","Name","ContactPerson","Phone","Email","Address","Notes","IsActive","IsDeleted","CreatedAtUtc")
      SELECT md5(tenant::text||job||token||i)::uuid,tenant,'DEMO · Công ty '||token||'-'||i,'Liên hệ mẫu '||i,
          '000000'||lpad(i::text,4,'0'),'quo-'||token||'-'||i||'@example.invalid','Địa chỉ kiểm thử','Tạo từ job định kỳ',true,false,now()
      FROM generate_series(1,amount) i ON CONFLICT DO NOTHING;
    WHEN 'quoting-products' THEN
      INSERT INTO quo."Products" ("Id","TenantId","Code","Name","Description","Unit","Price","Category","GroupId","IsActive","IsDeleted","CreatedAtUtc")
      SELECT md5(tenant::text||job||token||i)::uuid,tenant,'DEMO-AUTO-P-'||token||'-'||i,
          'DEMO · Dịch vụ '||token||'-'||i,'Mặt hàng kiểm thử','gói',250000+i*50000,g."Name",g."Id",true,false,now()
      FROM generate_series(1,amount) i
      JOIN LATERAL (SELECT * FROM quo."ProductGroups" WHERE "TenantId"=tenant AND "IsActive" AND NOT "IsDeleted" ORDER BY "Id" LIMIT 1) g ON true
      ON CONFLICT DO NOTHING;
    WHEN 'quoting-quotes' THEN
      IF author IS NULL THEN RETURN 0; END IF;
      WITH inserted AS (
        INSERT INTO quo."Quotations" ("Id","TenantId","QuotationNumber","CustomerId","CustomerName","CustomerContactPerson","CustomerEmail",
          "TemplateId","TemplateVersion","Status","IssueDate","ValidUntil","SubTotal","DiscountPercent","DiscountAmount","TaxPercent",
          "TaxAmount","TotalAmount","Notes","CreatedByUserId","IsDeleted","CreatedAtUtc","ShowDiscount","ShowGrandTotal","ShowQuantity","ShowSubTotal")
        SELECT md5(tenant::text||job||token||i)::uuid,tenant,'DEMO-Q-'||token||'-'||i,c."Id",c."Name",c."ContactPerson",c."Email",
          t."Id",t."CurrentVersion",'Draft',now(),now()+interval '30 days',p."Price",0,0,0,0,p."Price",'Báo giá kiểm thử',
          author,false,now(),true,true,true,true
        FROM generate_series(1,amount) i
        JOIN LATERAL (SELECT * FROM quo."Customers" WHERE "TenantId"=tenant AND "IsActive" AND NOT "IsDeleted" AND "Name" LIKE 'DEMO · %'
             ORDER BY "CreatedAtUtc" DESC,"Id" LIMIT 1 OFFSET (i-1)%4) c ON true
        JOIN LATERAL (SELECT * FROM quo."QuotationTemplates" WHERE "TenantId"=tenant AND "IsActive" AND NOT "IsDeleted"
             AND EXISTS(SELECT 1 FROM quo."QuotationTemplateVersions" v WHERE v."TenantId"=tenant AND v."TemplateId"="QuotationTemplates"."Id"
                     AND v."Version"="QuotationTemplates"."CurrentVersion" AND v."IsPublished")
             ORDER BY "Id" LIMIT 1) t ON true
        JOIN LATERAL (SELECT * FROM quo."Products" WHERE "TenantId"=tenant AND "IsActive" AND NOT "IsDeleted"
             ORDER BY "Price" DESC,"Id" LIMIT 1) p ON true
        ON CONFLICT DO NOTHING RETURNING "Id"
      ), items AS (
        INSERT INTO quo."QuotationItems" ("Id","TenantId","QuotationId","ProductId","ProductCode","ProductName","Unit","Quantity",
            "UnitPrice","DiscountPercent","DiscountAmount","TotalAmount","SortOrder","GroupSortOrder")
        SELECT gen_random_uuid(),tenant,q."Id",p."Id",p."Code",p."Name",p."Unit",1,p."Price",0,0,p."Price",0,0
        FROM inserted q CROSS JOIN LATERAL (SELECT * FROM quo."Products" WHERE "TenantId"=tenant AND "IsActive" AND NOT "IsDeleted"
                    ORDER BY "Price" DESC,"Id" LIMIT 1) p
      )
      INSERT INTO quo."QuotationHistories" ("Id","TenantId","QuotationId","Action","Description","CreatedByUserId","CreatedAtUtc")
      SELECT gen_random_uuid(),tenant,"Id",'Created','Tạo báo giá mẫu theo lịch',author,now() FROM inserted;
    WHEN 'landing-drafts' THEN
      IF author IS NULL THEN RETURN 0; END IF;
      WITH draft AS (
        INSERT INTO public."UserCustomizations" ("Id","TenantId","UserId","TemplateId","Title","Slug","ConfigJson",
          "IsPublished","IsDeleted","CreatedAtUtc","ModifiedAtUtc","LastVersionNumber","Revision")
        SELECT md5(tenant::text||job||token||i)::uuid,tenant,author,p."Id",'DEMO · Bản nháp '||token||'-'||i,
          'demo-auto-'||token||'-'||i,'{}',false,false,now(),now(),1,1
        FROM generate_series(1,amount) i JOIN LATERAL (
          SELECT "Id" FROM public."Templates" WHERE "TenantId"=tenant ORDER BY "Id" LIMIT 1 OFFSET (i-1)
        ) p ON true ON CONFLICT DO NOTHING RETURNING *
      )
      INSERT INTO public."CustomizationVersions" ("Id","TenantId","CustomizationId","VersionNumber","Title","ConfigJson",
         "CreatedAtUtc","IsPublic","RequestId","RequestHash","SourceRevision")
      SELECT gen_random_uuid(),tenant,"Id",1,"Title","ConfigJson",now(),false,gen_random_uuid(),md5("Id"::text),1 FROM draft;
    WHEN 'restaurant-reservations' THEN
      INSERT INTO restaurant."Reservations" ("Id","TenantId","Code","RequestId","TrackingHash","Name","Phone","Note","Guests",
          "StartsAtUtc","EndsAtUtc","CreatedAtUtc","Status","IsDemo")
      SELECT md5(tenant::text||job||token||i)::uuid,tenant,'DEMO-R-'||token||'-'||i,gen_random_uuid(),
          md5(gen_random_uuid()::text)||md5(gen_random_uuid()::text),'Khách mẫu '||i,'000000'||lpad(i::text,4,'0'),
          'Đặt bàn thử',2+i%3,((work_day+1)+time '18:00'+i*interval '5 minutes') AT TIME ZONE 'Asia/Ho_Chi_Minh',
          ((work_day+1)+time '20:00'+i*interval '5 minutes') AT TIME ZONE 'Asia/Ho_Chi_Minh',now(),0,true
      FROM generate_series(1,amount) i ON CONFLICT DO NOTHING;
    WHEN 'photo-orders' THEN
      WITH inserted AS (
        INSERT INTO photo."Orders" ("Id","TenantId","OrderCode","CustomerName","CustomerPhone","CustomerEmail","DeliveryMethod","PaymentMethod",
          "Notes","SubTotal","DiscountTotal","GrandTotal","TotalPhotoCount","Status","Revision","CreatedAtUtc","ComboDiscountTotal","PaymentStatus")
        SELECT md5(tenant::text||job||token||i)::uuid,tenant,'DEMO-PA-'||token||'-'||i,'Khách in ảnh mẫu '||i,'000000'||lpad(i::text,4,'0'),
          'photo-'||token||'-'||i||'@example.invalid','Pickup','Cash','Đơn kiểm thử, không thu tiền',p."BasePrice",0,p."BasePrice",1,'Completed',1,now(),0,'Unpaid'
        FROM generate_series(1,amount) i CROSS JOIN LATERAL (
          SELECT * FROM photo."Products" WHERE "TenantId"=tenant AND "PricingMode"='PerPrintSizeTier' AND "IsActive" AND NOT "IsDeleted"
          ORDER BY "Id" LIMIT 1
        ) p ON CONFLICT DO NOTHING RETURNING "Id"
      )
      INSERT INTO photo."OrderItems" ("Id","TenantId","OrderId","ProductId","ProductName","WidthCm","HeightCm","TurnaroundMode","Quantity",
          "UnitPrice","LineTotal","PhotoFilesJson","SendAlbumLater")
      SELECT gen_random_uuid(),tenant,o."Id",p."Id",p."Name",20,30,'Standard',1,p."BasePrice",p."BasePrice",'[]',true
      FROM inserted o CROSS JOIN LATERAL (SELECT * FROM photo."Products" WHERE "TenantId"=tenant AND "PricingMode"='PerPrintSizeTier'
          AND "IsActive" AND NOT "IsDeleted" ORDER BY "Id" LIMIT 1) p;
    WHEN 'travel-departures' THEN
      INSERT INTO travel."Departures" ("Id","TenantId","TourId","GuideId","StartsAtUtc","EndsAtUtc","LocalDate","Capacity","IsOpen")
      SELECT md5(tenant::text||job||token||i)::uuid,tenant,t."Id",g."Id",
          ((work_day+14)+time '09:00') AT TIME ZONE t."TimeZone",((work_day+14)+time '16:00') AT TIME ZONE t."TimeZone",
          work_day+14,12,true
      FROM generate_series(1,amount) i JOIN LATERAL (SELECT * FROM travel."Tours" WHERE "TenantId"=tenant AND "IsPublished" AND "Slug" LIKE 'demo-%'
          ORDER BY "Id" LIMIT 1 OFFSET (i-1)) t ON true
      LEFT JOIN LATERAL (SELECT "Id" FROM travel."Guides" WHERE "TenantId"=tenant AND "IsActive" AND t."Id"=ANY("TourIds") ORDER BY "Id" LIMIT 1) g ON true
      ON CONFLICT DO NOTHING;
    WHEN 'travel-bookings' THEN
      INSERT INTO travel."Bookings" ("Id","TenantId","DepartureId","GuideId","Code","AccessHash","RequestHash","Name","Email","Phone",
          "Guests","Amount","Status","CreatedAtUtc","ExpiresAtUtc","SnapshotJson")
      SELECT md5(tenant::text||job||token||i)::uuid,tenant,d."Id",d."GuideId",'DEMO-TB-'||token||'-'||i,
          md5(gen_random_uuid()::text)||md5(gen_random_uuid()::text),md5(tenant::text||job||token||i),'Khách tour mẫu '||i,
          'travel-'||token||'-'||i||'@example.invalid','000000'||lpad(i::text,4,'0'),1,t."Price",'Expired',
          now()-interval '1 hour',now()-interval '30 minutes',
          jsonb_build_object('title',t."Title",'destination',t."Destination",'timeZone',t."TimeZone",'meetingPoint',t."MeetingPoint",
              'policy',t."Policy",'startsAtUtc',d."StartsAtUtc",'endsAtUtc',d."EndsAtUtc",'guide',g."Name",'itinerary',t."ItineraryJson"::jsonb)::text
      FROM generate_series(1,amount) i JOIN LATERAL (
          SELECT d.* FROM travel."Departures" d JOIN travel."Tours" t ON t."TenantId"=tenant AND t."Id"=d."TourId"
          WHERE d."TenantId"=tenant AND d."GuideId" IS NOT NULL AND t."Slug" LIKE 'demo-%'
          ORDER BY d."StartsAtUtc" DESC,d."Id" LIMIT 1 OFFSET (i-1)
      ) d ON true JOIN travel."Tours" t ON t."TenantId"=tenant AND t."Id"=d."TourId"
      JOIN travel."Guides" g ON g."TenantId"=tenant AND g."Id"=d."GuideId"
      ON CONFLICT DO NOTHING;
    WHEN 'photo-support' THEN
      INSERT INTO photo."SupportRequests" ("Id","TenantId","TicketCode","FullName","Phone","Email","Topic","Priority","OrderCode",
          "Message","Status","Revision","CreatedAtUtc")
      SELECT md5(tenant::text||job||token||i)::uuid,tenant,'DEMO-PS-'||token||'-'||i,o."CustomerName",o."CustomerPhone",o."CustomerEmail",
          'Tiến độ đơn in','Normal',o."OrderCode",'Yêu cầu hỗ trợ kiểm thử','New',1,now()
      FROM generate_series(1,amount) i JOIN LATERAL (
          SELECT * FROM photo."Orders" WHERE "TenantId"=tenant AND "OrderCode" LIKE 'DEMO-%'
          ORDER BY "CreatedAtUtc" DESC,"Id" LIMIT 1 OFFSET (i-1)
      ) o ON true ON CONFLICT DO NOTHING;
    WHEN 'restaurant-stock' THEN
      WITH source AS (
        SELECT "Id","Name","Code","Unit","OnHand" FROM restaurant."Ingredients"
        WHERE "TenantId"=tenant AND "Code" LIKE 'DEMO-ING-%' AND "IsActive" ORDER BY "Code" LIMIT amount FOR UPDATE
      ), numbered AS (
        SELECT *,row_number() OVER (ORDER BY "Code") i FROM source
      ), inserted AS (
        INSERT INTO restaurant."StockDocuments" ("Id","TenantId","RequestId","Kind","Reference","Note","CreatedAtUtc","RequestHash","Total")
        SELECT md5(tenant::text||job||token||i)::uuid,tenant,gen_random_uuid(),0,'DEMO-AUTO-IN-'||token||'-'||i,
          'Phiếu nhập kiểm thử',now(),md5(tenant::text||job||token||i),0
        FROM numbered ON CONFLICT DO NOTHING RETURNING "Id"
      ), lines AS (
        INSERT INTO restaurant."StockLines" ("Id","TenantId","StockDocumentId","IngredientId","IngredientName","Unit","Delta","BalanceAfter")
        SELECT gen_random_uuid(),tenant,d."Id",n."Id",n."Name",n."Unit",2,n."OnHand"+2
        FROM numbered n JOIN inserted d ON d."Id"=md5(tenant::text||job||token||n.i)::uuid RETURNING "IngredientId","BalanceAfter"
      )
      UPDATE restaurant."Ingredients" p SET "OnHand"=l."BalanceAfter" FROM lines l WHERE p."TenantId"=tenant AND p."Id"=l."IngredientId";
    WHEN 'vfit-receipts' THEN
      WITH source AS (
        SELECT k.*,p."Name" AS product_name FROM vfit."ProductVariantSkus" k
        JOIN vfit."Products" p ON p."TenantId"=tenant AND p."Id"=k."ProductId"
        WHERE k."TenantId"=tenant AND k."SkuCode" LIKE 'DEMO-VSKU-%' AND k."IsActive" ORDER BY k."SkuCode" LIMIT 1
      ), inserted AS (
        INSERT INTO vfit."StockReceipts" ("Id","TenantId","ReceiptCode","SupplierName","WarehouseLocation","Note","Status",
          "TotalQuantity","TotalCost","CreatedAtUtc","Revision")
        SELECT md5(tenant::text||job||token||i)::uuid,tenant,'DEMO-AUTO-VR-'||token||'-'||i,
          'Nhà cung cấp mẫu','Kho kiểm thử','Phiếu nháp theo lịch','Draft',2,2*s."AverageCost",now(),1
        FROM generate_series(1,amount) i CROSS JOIN source s ON CONFLICT DO NOTHING RETURNING "Id"
      )
      INSERT INTO vfit."StockReceiptItems" ("Id","TenantId","ReceiptId","VariantSkuId","ProductId","SkuCode","ProductName","Size",
          "ColorName","Quantity","UnitCost","LineTotal")
      SELECT gen_random_uuid(),tenant,r."Id",s."Id",s."ProductId",s."SkuCode",s.product_name,s."Size",s."ColorName",2,s."AverageCost",2*s."AverageCost"
      FROM inserted r CROSS JOIN source s;
    WHEN 'vfit-orders' THEN
      WITH source AS (
        SELECT p."Id" product_id,p."Name",p."ThumbnailUrl",p."BasePrice",k."Id" sku_id,k."SkuCode",k."Size",k."ColorName",k."ColorHex"
        FROM vfit."Products" p JOIN vfit."ProductVariantSkus" k ON k."TenantId"=tenant AND k."ProductId"=p."Id" AND k."IsActive"
        WHERE p."TenantId"=tenant AND p."IsActive" ORDER BY p."Id",k."Id" LIMIT 1
      ), inserted AS (
        INSERT INTO vfit."Orders" ("Id","TenantId","OrderCode","CustomerName","CustomerPhone","CustomerEmail","DeliveryMethod","ShippingFee",
          "PaymentMethod","PaymentStatus","OrderStatus","SubTotal","DiscountTotal","GrandTotal","Notes","CreatedAtUtc","IsDemo","Revision")
        SELECT md5(tenant::text||job||token||i)::uuid,tenant,'DEMO-VA-'||token||'-'||i,'Khách mẫu '||i,'000000'||lpad(i::text,4,'0'),
          'vfit-'||token||'-'||i||'@example.invalid','StandardShipping',0,'MoMo','Unpaid','Cancelled',"BasePrice",0,"BasePrice",
          'Đơn kiểm thử đã hủy, không giữ tồn kho',now(),true,1 FROM generate_series(1,amount) i CROSS JOIN source
        ON CONFLICT DO NOTHING RETURNING "Id"
      )
      INSERT INTO vfit."OrderItems" ("Id","TenantId","OrderId","ProductId","VariantSkuId","SkuCode","ProductName","Size",
          "ColorName","ColorHex","ThumbnailUrl","UnitPrice","Quantity","LineTotal")
      SELECT gen_random_uuid(),tenant,o."Id",s.product_id,s.sku_id,s."SkuCode",s."Name",s."Size",s."ColorName",s."ColorHex",s."ThumbnailUrl",
          s."BasePrice",1,s."BasePrice" FROM inserted o CROSS JOIN source s;
    ELSE RAISE EXCEPTION 'Unknown job';
    END CASE;
    GET DIAGNOSTICS affected=ROW_COUNT;
    RETURN affected;
END;
$$;
REVOKE EXECUTE ON FUNCTION automation.run_scenario(text,uuid,date,integer) FROM PUBLIC,anon,authenticated;
