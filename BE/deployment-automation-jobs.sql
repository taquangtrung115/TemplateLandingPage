CREATE OR REPLACE FUNCTION automation.tick(run_clock timestamptz DEFAULT clock_timestamp())
RETURNS integer LANGUAGE plpgsql SET search_path=pg_catalog AS $$
DECLARE j automation.jobs%ROWTYPE; work_day date; run_id bigint; changed integer; processed integer:=0; failure_state text;
        manual boolean; due_at timestamptz; retry_at timestamptz;
BEGIN
    IF NOT pg_try_advisory_xact_lock(hashtextextended('oneportal:demo-automation',0)) THEN RETURN 0; END IF;
    FOR j IN SELECT * FROM automation.jobs WHERE enabled AND least(next_run_at,requested_at)<=run_clock
        ORDER BY least(next_run_at,requested_at),key LIMIT 20 FOR UPDATE
    LOOP
        manual:=j.requested_at IS NOT NULL AND j.requested_at<=run_clock AND j.requested_at<j.next_run_at;
        due_at:=CASE WHEN manual THEN j.requested_at ELSE j.next_run_at END;
        work_day:=CASE WHEN manual THEN j.requested_for ELSE (due_at AT TIME ZONE 'Asia/Ho_Chi_Minh')::date END;
        retry_at:=NULL;
        INSERT INTO automation.runs (job_key,scheduled_at,status,work_day,requested_by)
        VALUES (j.key,due_at,'running',work_day,CASE WHEN manual THEN j.requested_by END)
        ON CONFLICT DO NOTHING RETURNING id INTO run_id;
        IF run_id IS NOT NULL THEN
            BEGIN
                changed:=0;
                IF (manual OR j.key='hrm-year-start' OR (run_clock AT TIME ZONE 'Asia/Ho_Chi_Minh')::date=work_day) AND EXISTS (
                    SELECT 1 FROM platform."Tenants" t JOIN platform."TenantApplications" a ON a."TenantId"=t."Id"
                    WHERE t."Id"=j.tenant_id AND t."Key"='personal' AND t."IsActive" AND a."AppKey"=j.app_key
                        AND a."IsEnabled" AND a."ProvisioningStatus"='Ready'
                ) THEN
                    IF j.key='hrm-year-start' THEN
                        changed:=automation.run_hrm_year(j.tenant_id,extract(year FROM
                            CASE WHEN manual THEN work_day ELSE (run_clock AT TIME ZONE 'Asia/Ho_Chi_Minh')::date END)::int);
                    ELSIF j.key='hrm-leave-reset' THEN
                        changed:=automation.run_hrm_leave(j.tenant_id,work_day);
                    ELSIF j.app_key='hrm' THEN
                        changed:=automation.run_hrm(j.key,j.tenant_id,work_day);
                    ELSE
                        changed:=automation.run_scenario(j.key,j.tenant_id,work_day,j.quantity);
                    END IF;
                END IF;
                UPDATE automation.runs SET finished_at=clock_timestamp(), affected=changed,
                    status=CASE WHEN changed>0 THEN 'succeeded' ELSE 'skipped' END,
                    detail=CASE WHEN changed=0 THEN 'Không có dữ liệu phù hợp hoặc bản ghi đã tồn tại.' END
                WHERE id=run_id;
            EXCEPTION WHEN OTHERS THEN
                GET STACKED DIAGNOSTICS failure_state=RETURNED_SQLSTATE;
                UPDATE automation.runs SET finished_at=clock_timestamp(),status='failed',
                    detail='Lỗi database '||failure_state WHERE id=run_id;
                RAISE LOG 'OnePortal demo job % failed [%]: %',j.key,failure_state,SQLERRM;
                IF NOT manual AND ((run_clock+interval '15 minutes') AT TIME ZONE 'Asia/Ho_Chi_Minh')::date=work_day
                    AND (SELECT count(*) FROM automation.runs
                        WHERE job_key=j.key AND status='failed' AND requested_by IS NULL
                            AND (scheduled_at AT TIME ZONE 'Asia/Ho_Chi_Minh')::date=work_day)<3
                THEN retry_at:=run_clock+interval '15 minutes'; END IF;
            END;
            processed:=processed+1;
        END IF;
        UPDATE automation.jobs SET
          next_run_at=CASE WHEN manual THEN j.next_run_at ELSE
            coalesce(retry_at,automation.next_run(j.cadence,j.interval_days,j.month_day,j.local_time,run_clock)) END,
          requested_at=CASE WHEN NOT manual THEN j.requested_at END,
          requested_for=CASE WHEN NOT manual THEN j.requested_for END,
          requested_by=CASE WHEN NOT manual THEN j.requested_by END
        WHERE key=j.key;
    END LOOP;
    RETURN processed;
END;
$$;
REVOKE EXECUTE ON FUNCTION automation.tick(timestamptz) FROM PUBLIC,anon,authenticated;

INSERT INTO automation.jobs(key,tenant_id,app_key,title,description,cadence,interval_days,month_day,local_time,quantity,adjustable_quantity,next_run_at)
SELECT v.key,t."Id",v.app_key,v.title,v.description,v.cadence,v.frequency,v.month_day,v.local_time,v.quantity,
       v.app_key<>'hrm',
       automation.next_run(v.cadence,v.frequency,v.month_day,v.local_time,now(),true)
FROM platform."Tenants" t CROSS JOIN (VALUES
 ('hrm-year-start','hrm','Khởi tạo kỳ công và kỳ lương đầu năm','Bổ sung kỳ công và kỳ lương nháp cho năm mới.','annual',1,1,time '00:15',1),
 ('hrm-leave-reset','hrm','Khởi tạo và chuyển quỹ phép','Kiểm tra hằng ngày, bổ sung quỹ phép theo ngày reset và chính sách chuyển phép của HRM.','daily',1,1,time '00:20',1),
 ('hrm-punch-in','hrm','Chấm công vào ca HC','Tạo giờ vào cho nhân viên demo có ca HC từ thứ Hai đến thứ Sáu.','daily',1,1,time '08:05',1),
 ('hrm-punch-out','hrm','Chấm công ra ca HC','Tạo giờ ra theo ca HC cho nhân viên demo.','daily',1,1,time '17:35',1),
 ('hrm-daily','hrm','Tổng hợp công ngày','Tổng hợp giờ vào, giờ ra và công demo theo ngày.','daily',1,1,time '18:00',1),
 ('hrm-monthly','hrm','Tính công tháng','Cập nhật bảng công demo của tháng trước nếu kỳ công đang mở.','monthly',1,1,time '07:00',1),
 ('hrm-payroll','hrm','Tính lương mẫu','Tạo phiếu lương cơ bản cho nhân viên demo từ kỳ công tháng trước.','monthly',1,1,time '07:15',1),
 ('quoting-customers','quoting','Tạo khách hàng mẫu','Tạo liên hệ kiểm thử để dùng trong báo giá.','interval',3,1,time '08:30',1),
 ('quoting-products','quoting','Tạo sản phẩm mẫu','Thêm mặt hàng vào một nhóm sản phẩm đang hoạt động.','interval',3,1,time '08:35',1),
 ('quoting-quotes','quoting','Tạo báo giá nháp','Tạo báo giá mẫu kèm dòng sản phẩm và lịch sử.','daily',1,1,time '09:00',4),
 ('landing-drafts','landing','Tạo bản nháp Landing','Tạo bản nháp từ template kèm phiên bản đầu tiên.','daily',1,1,time '09:10',1),
 ('photo-orders','photoprint','Tạo đơn in mẫu','Tạo đơn nhận tại cửa hàng kèm dòng sản phẩm.','daily',1,1,time '09:20',2),
 ('restaurant-reservations','restaurant','Tạo đặt bàn mẫu','Tạo yêu cầu đặt bàn chờ xử lý cho ngày hôm sau.','daily',1,1,time '09:25',2),
 ('travel-departures','travel','Tạo lịch khởi hành mẫu','Mở lịch khởi hành cho tour mẫu sau 14 ngày.','daily',1,1,time '09:30',2),
 ('vfit-orders','virtualfit','Tạo đơn Virtual Fit mẫu','Tạo đơn đã hủy và chi tiết để test lịch sử.','daily',1,1,time '09:35',2),
 ('travel-bookings','travel','Tạo booking mẫu','Tạo booking đã hết hạn để kiểm tra lịch sử mà không giữ chỗ.','daily',1,1,time '10:00',2),
 ('photo-support','photoprint','Tạo yêu cầu hỗ trợ in ảnh','Tạo phiếu hỗ trợ gắn với đơn in mẫu.','interval',2,1,time '10:10',1),
 ('restaurant-stock','restaurant','Nhập nguyên liệu mẫu','Tạo phiếu nhập và cập nhật tồn riêng của nguyên liệu demo.','interval',3,1,time '10:15',2),
 ('vfit-receipts','virtualfit','Tạo phiếu nhập nháp','Tạo phiếu nhập hàng chưa xác nhận cho SKU demo.','interval',3,1,time '10:20',1)
) v(key,app_key,title,description,cadence,frequency,month_day,local_time,quantity)
WHERE t."Key"='personal' AND t."IsActive" ON CONFLICT(key) DO NOTHING;

UPDATE automation.jobs SET adjustable_quantity=false, quantity=1,
    title='Khởi tạo kỳ công và kỳ lương đầu năm', description='Bổ sung kỳ công và kỳ lương nháp cho năm mới.'
WHERE key='hrm-year-start' AND adjustable_quantity;
