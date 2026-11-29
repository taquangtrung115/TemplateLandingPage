-- Default policies and role relationships for the existing production test workspace.
-- Approval stage roles are scoped to HRM. No account or application permission is elevated.
DO $seed$
DECLARE tenant uuid; lead_id uuid; lead_user uuid; staff uuid; shift uuid; sample_day date;
BEGIN
    SELECT "Id" INTO STRICT tenant FROM platform."Tenants" WHERE "Key"='personal' AND "IsActive";
    SELECT e."Id",u."Id" INTO lead_id,lead_user
    FROM hrm."Employees" e JOIN public."Users" u ON u."Id"=e."UserId" AND u."IsActive"
    WHERE e."TenantId"=tenant AND e."Status"<>'Terminated' AND NOT e."IsDemo"
      AND EXISTS (SELECT 1 FROM platform."TenantApplications" a
        WHERE a."TenantId"=tenant AND a."AppKey"='hrm' AND a."IsEnabled")
    ORDER BY e."Id" LIMIT 1;

    UPDATE hrm."Employees" SET "ManagerId"=lead_id,"Revision"="Revision"+1
    WHERE "TenantId"=tenant AND "IsDemo" AND "ManagerId" IS NULL AND lead_id IS NOT NULL;

    INSERT INTO hrm."LeavePolicies" ("Id","TenantId","ResetMonth","ResetDay","AnnualDays","CarryoverLimit",
        "AllowProxyRequests","ApprovalFlowsJson","Revision")
    VALUES (md5(tenant::text||':hrm-leave-policy')::uuid,tenant,1,1,12,0,true,
        '[{"Kind":"Leave","Stages":[{"Name":"HR kiểm tra ngày và quỹ phép","Approver":"HR","EmployeeId":null}]},
          {"Kind":"Overtime","Stages":[{"Name":"Kiểm tra giờ và giới hạn tăng ca","Approver":"HR","EmployeeId":null}]},
          {"Kind":"Insurance","Stages":[{"Name":"Đối soát hồ sơ BHXH","Approver":"HR","EmployeeId":null}]},
          {"Kind":"Welfare","Stages":[{"Name":"Kiểm tra chính sách phúc lợi","Approver":"HR","EmployeeId":null}]},
          {"Kind":"Trip","Stages":[{"Name":"Kiểm tra lịch công tác","Approver":"HR","EmployeeId":null}]},
          {"Kind":"Vehicle","Stages":[{"Name":"Kiểm tra lịch xe","Approver":"HR","EmployeeId":null}]},
          {"Kind":"Correction","Stages":[{"Name":"Đối chiếu lượt chấm công","Approver":"HR","EmployeeId":null}]}]',1)
    ON CONFLICT ("TenantId") DO NOTHING;

    PERFORM automation.run_hrm_year(tenant,extract(year FROM now() AT TIME ZONE 'Asia/Ho_Chi_Minh')::int);
    PERFORM automation.run_hrm_leave(tenant,(now() AT TIME ZONE 'Asia/Ho_Chi_Minh')::date);

    SELECT "Id" INTO staff FROM hrm."Employees" WHERE "TenantId"=tenant AND "EmployeeCode" LIKE 'DEMO-EMP-%'
        AND "IsDemo" AND "ManagerId"=lead_id ORDER BY "EmployeeCode" LIMIT 1;
    SELECT "Id" INTO shift FROM hrm."ShiftDefinitions" WHERE "TenantId"=tenant AND "Code"='HC' AND "IsActive";
    sample_day:=date_trunc('week',now() AT TIME ZONE 'Asia/Ho_Chi_Minh')::date+7;
    IF staff IS NOT NULL AND shift IS NOT NULL AND lead_user IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM hrm."Requests" WHERE "Id"=md5(tenant::text||':hrm-approval-example')::uuid
    ) THEN
        INSERT INTO hrm."ShiftAssignments" ("Id","TenantId","EmployeeId","ShiftId","WorkDate","Revision")
        VALUES (gen_random_uuid(),tenant,staff,shift,sample_day,1) ON CONFLICT DO NOTHING;
        INSERT INTO hrm."Requests" ("Id","TenantId","EmployeeId","Kind","Subject","Note","StartDate","EndDate","Quantity",
            "Status","ReviewNote","CreatedAtUtc","Revision","BenefitType","IsTaxExempt","PayoutMode","LeaveType","LeaveYear",
            "SubmittedByUserId","ApprovalWorkflowJson","ApprovalStep","PendingApproverUserId")
        VALUES (md5(tenant::text||':hrm-approval-example')::uuid,tenant,staff,'Leave','DEMO · Đơn phép qua hai cấp',
            'Mẫu để kiểm thử cấp quản lý trực tiếp và HR duyệt cuối.',sample_day,sample_day,1,'Pending','',now(),1,'',false,'',
            'Annual',extract(year FROM sample_day)::int,lead_user,
            jsonb_build_object('Stages',jsonb_build_array(jsonb_build_object('Name','Quản lý trực tiếp duyệt','UserId',lead_user)),
                'History','[]'::jsonb)::text,0,lead_user)
        ON CONFLICT DO NOTHING;
    END IF;
END;
$seed$;
