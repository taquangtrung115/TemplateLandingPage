CREATE TABLE IF NOT EXISTS automation.hrm_daily (
    tenant_id uuid NOT NULL,
    employee_id uuid NOT NULL,
    work_date date NOT NULL,
    first_in timestamptz,
    last_out timestamptz,
    paid_days numeric NOT NULL,
    PRIMARY KEY (tenant_id,employee_id,work_date),
    FOREIGN KEY (tenant_id,employee_id) REFERENCES hrm."Employees"("TenantId","Id") ON DELETE CASCADE
);

CREATE OR REPLACE FUNCTION automation.run_hrm(job text, tenant uuid, work_day date)
RETURNS integer LANGUAGE plpgsql SET search_path=pg_catalog AS $$
DECLARE affected integer; month_start date; month_end date; period uuid; payroll uuid;
        period_state text; standard numeric; pay_date date; rule hrm."StatutoryRules"%ROWTYPE;
BEGIN
    IF job IN ('hrm-punch-in','hrm-punch-out') THEN
        IF extract(isodow FROM work_day)>5 OR EXISTS (
            SELECT 1 FROM hrm."Holidays" WHERE "TenantId"=tenant AND "HolidayDate"=work_day
        ) THEN RETURN 0; END IF;

        INSERT INTO hrm."ShiftAssignments" ("Id","TenantId","EmployeeId","ShiftId","WorkDate","Revision")
        SELECT gen_random_uuid(),tenant,e."Id",s."Id",work_day,1
        FROM hrm."Employees" e JOIN hrm."ShiftDefinitions" s ON s."TenantId"=tenant AND s."Code"='HC' AND s."IsActive"
        WHERE e."TenantId"=tenant AND e."IsDemo" AND e."Status"='Active' AND e."HireDate"<=work_day
        ON CONFLICT DO NOTHING;

        INSERT INTO hrm."Punches" ("Id","TenantId","EmployeeId","BranchId","RequestId","WorkDate",
            "PunchedAtUtc","Direction","Source","RecordedByUserId")
        SELECT md5(tenant::text||':'||e."Id"||':'||work_day||':'||job)::uuid, tenant,e."Id",e."BranchId",
            md5(tenant::text||':'||e."Id"||':'||work_day||':'||job||':request')::uuid,
            work_day,(work_day+CASE WHEN job='hrm-punch-in' THEN s."StartTime" ELSE s."EndTime" END) AT TIME ZONE 'Asia/Ho_Chi_Minh',
            CASE WHEN job='hrm-punch-in' THEN 'In' ELSE 'Out' END,'Demo',author."UserId"
        FROM hrm."Employees" e
        JOIN hrm."ShiftAssignments" a ON a."TenantId"=tenant AND a."EmployeeId"=e."Id" AND a."WorkDate"=work_day
        JOIN hrm."ShiftDefinitions" s ON s."TenantId"=tenant AND s."Id"=a."ShiftId" AND s."Code"='HC' AND s."IsActive"
        CROSS JOIN LATERAL (
            SELECT "UserId" FROM platform."TenantWorkspaceMemberships" WHERE "TenantId"=tenant ORDER BY "Id" LIMIT 1
        ) author
        WHERE e."TenantId"=tenant AND e."IsDemo" AND e."Status"='Active'
          AND ((work_day+CASE WHEN job='hrm-punch-in' THEN s."StartTime" ELSE s."EndTime" END) AT TIME ZONE 'Asia/Ho_Chi_Minh')<=clock_timestamp()
          AND NOT EXISTS (SELECT 1 FROM hrm."Requests" r WHERE r."TenantId"=tenant AND r."EmployeeId"=e."Id"
              AND r."Kind" IN ('Leave','Trip') AND r."Status"='Approved' AND work_day BETWEEN r."StartDate" AND r."EndDate")
          AND NOT EXISTS (SELECT 1 FROM hrm."Punches" p WHERE p."TenantId"=tenant AND p."EmployeeId"=e."Id"
              AND p."WorkDate"=work_day AND p."Direction"=CASE WHEN job='hrm-punch-in' THEN 'In' ELSE 'Out' END)
        ON CONFLICT DO NOTHING;
        GET DIAGNOSTICS affected=ROW_COUNT;
        RETURN affected;
    END IF;

    IF job='hrm-daily' THEN
        INSERT INTO automation.hrm_daily (tenant_id,employee_id,work_date,first_in,last_out,paid_days)
        SELECT tenant,e."Id",work_day,p.first_in,p.last_out,
            CASE WHEN (p.first_in IS NOT NULL AND p.last_out>p.first_in) OR EXISTS (
                SELECT 1 FROM hrm."Requests" r WHERE r."TenantId"=tenant AND r."EmployeeId"=e."Id"
                AND r."Kind" IN ('Leave','Trip') AND r."Status"='Approved' AND work_day BETWEEN r."StartDate" AND r."EndDate"
            ) THEN 1 ELSE 0 END
        FROM hrm."Employees" e JOIN hrm."ShiftAssignments" a
          ON a."TenantId"=tenant AND a."EmployeeId"=e."Id" AND a."WorkDate"=work_day
        LEFT JOIN LATERAL (
          SELECT min("PunchedAtUtc") FILTER (WHERE "Direction"='In') first_in,
                 max("PunchedAtUtc") FILTER (WHERE "Direction"='Out') last_out
          FROM hrm."Punches" WHERE "TenantId"=tenant AND "EmployeeId"=e."Id" AND "WorkDate"=work_day
        ) p ON true
        WHERE e."TenantId"=tenant AND e."IsDemo" AND e."Status"='Active'
        ON CONFLICT (tenant_id,employee_id,work_date) DO UPDATE
        SET first_in=excluded.first_in,last_out=excluded.last_out,paid_days=excluded.paid_days;
        GET DIAGNOSTICS affected=ROW_COUNT;
        RETURN affected;
    END IF;

    month_start:=(date_trunc('month',work_day)-interval '1 month')::date;
    month_end:=date_trunc('month',work_day)::date-1;
    IF job='hrm-monthly' THEN
        IF NOT EXISTS(SELECT 1 FROM automation.hrm_daily WHERE tenant_id=tenant AND work_date BETWEEN month_start AND month_end) THEN RETURN 0; END IF;
        SELECT count(*) INTO standard FROM generate_series(0,month_end-month_start) n
        WHERE extract(isodow FROM month_start+n)<=5;
        INSERT INTO hrm."AttendancePeriods" ("Id","TenantId","StartDate","EndDate","StandardDays","Status","Revision")
        VALUES (md5(tenant::text||':attendance:'||month_start)::uuid,tenant,month_start,month_end,standard,'Open',1)
        ON CONFLICT DO NOTHING;
        SELECT "Id","Status","StandardDays" INTO period,period_state,standard
        FROM hrm."AttendancePeriods" WHERE "TenantId"=tenant AND "StartDate"=month_start FOR UPDATE;
        IF period_state IS DISTINCT FROM 'Open' THEN RETURN 0; END IF;

        INSERT INTO hrm."Timesheets" ("Id","TenantId","PeriodId","EmployeeId","PaidDays","OvertimeHours","UnpaidDays")
        SELECT md5(period::text||':'||employee_id)::uuid,tenant,period,employee_id,
            least(standard,sum(paid_days)),0, greatest(0,least(standard,count(*))-sum(paid_days))
        FROM automation.hrm_daily WHERE tenant_id=tenant AND work_date BETWEEN month_start AND month_end
        GROUP BY employee_id
        ON CONFLICT ("TenantId","PeriodId","EmployeeId") DO UPDATE SET
          "PaidDays"=excluded."PaidDays","UnpaidDays"=excluded."UnpaidDays"
          WHERE hrm."Timesheets"."ConfirmedAtUtc" IS NULL;
        GET DIAGNOSTICS affected=ROW_COUNT;
        RETURN affected;
    END IF;

    SELECT "Id","StandardDays" INTO period,standard FROM hrm."AttendancePeriods"
    WHERE "TenantId"=tenant AND "StartDate"=month_start FOR UPDATE;
    IF period IS NULL OR NOT EXISTS (
        SELECT 1 FROM hrm."Timesheets" t JOIN hrm."Employees" e ON e."TenantId"=tenant AND e."Id"=t."EmployeeId"
        WHERE t."TenantId"=tenant AND t."PeriodId"=period AND e."IsDemo"
    ) THEN RETURN 0; END IF;

    pay_date:=month_end+5;
    SELECT * INTO rule FROM hrm."StatutoryRules"
    WHERE "TenantId"=tenant AND "EffectiveFrom"<=pay_date ORDER BY "EffectiveFrom" DESC LIMIT 1;
    IF rule."Id" IS NULL THEN RETURN 0; END IF;
    payroll:=md5(tenant::text||':demo-payroll:'||month_start)::uuid;
    INSERT INTO hrm."PayrollPeriods" ("Id","TenantId","AttendancePeriodId","StatutoryRuleId","PayDate","Status","Revision")
    VALUES (payroll,tenant,period,rule."Id",pay_date,'Calculated',1)
    ON CONFLICT DO NOTHING;
    IF NOT EXISTS (SELECT 1 FROM hrm."PayrollPeriods" WHERE "TenantId"=tenant AND "Id"=payroll AND "Status"='Calculated') THEN RETURN 0; END IF;

    -- The demo scenario uses a simple salaried contract under the personal deduction, with no overtime.
    INSERT INTO hrm."Payslips" ("Id","TenantId","PeriodId","EmployeeId","EmployeeCode","EmployeeName","StandardDays",
        "PaidDays","BaseSalary","OvertimePay","OvertimeExempt","Gross","InsuranceBase","EmployeeInsurance","EmployerInsurance",
        "UnionFee","Tax","Net","EmployerCost","EmployeeHealth","EmployeeSocial","EmployeeUnemployment","IsInsuranceSuspended","WelfarePay")
    SELECT md5(payroll::text||':'||e."Id")::uuid,tenant,payroll,e."Id",e."EmployeeCode",e."FullName",standard,s."PaidDays",
        c."BaseSalary",0,0,a.gross,0,0,0,0,0,a.gross,a.gross,0,0,0,true,0
    FROM hrm."Timesheets" s
    JOIN hrm."Employees" e ON e."TenantId"=tenant AND e."Id"=s."EmployeeId" AND e."IsDemo"
    JOIN LATERAL (SELECT "BaseSalary" FROM hrm."LaborContracts" WHERE "TenantId"=tenant AND "EmployeeId"=e."Id"
        AND "ContractNumber" LIKE 'DEMO-HDC-%' AND "Status"='Active' AND "EffectiveFrom"<=month_end
        AND ("EffectiveTo" IS NULL OR "EffectiveTo">=month_end) ORDER BY "EffectiveFrom" DESC LIMIT 1) c ON true
    CROSS JOIN LATERAL (SELECT round(c."BaseSalary"*s."PaidDays"/standard,0) gross) a
    WHERE s."TenantId"=tenant AND s."PeriodId"=period AND a.gross<=rule."PersonalDeduction"
    ON CONFLICT ("Id") DO UPDATE SET "PaidDays"=excluded."PaidDays","Gross"=excluded."Gross",
      "Net"=excluded."Net","EmployerCost"=excluded."EmployerCost";
    GET DIAGNOSTICS affected=ROW_COUNT;
    RETURN affected;
END;
$$;
REVOKE EXECUTE ON FUNCTION automation.run_hrm(text,uuid,date) FROM PUBLIC,anon,authenticated;
