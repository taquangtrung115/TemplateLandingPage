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
              AND ((r."Kind" IN ('Leave','Trip') AND r."Status"='Approved') OR
                   (r."Kind"='Insurance' AND r."BenefitType"='Sickness' AND r."Status" IN ('Approved','Disbursed')))
              AND work_day BETWEEN r."StartDate" AND r."EndDate")
          AND NOT EXISTS (SELECT 1 FROM hrm."Punches" p WHERE p."TenantId"=tenant AND p."EmployeeId"=e."Id"
              AND p."WorkDate"=work_day AND p."Direction"=CASE WHEN job='hrm-punch-in' THEN 'In' ELSE 'Out' END)
        ON CONFLICT DO NOTHING;
        GET DIAGNOSTICS affected=ROW_COUNT;
        RETURN affected;
    END IF;

    IF job='hrm-daily' THEN
        INSERT INTO automation.hrm_daily (tenant_id,employee_id,work_date,first_in,last_out,paid_days)
        SELECT tenant,e."Id",work_day,p.first_in,p.last_out,
            CASE WHEN EXISTS (
                SELECT 1 FROM hrm."Holidays" h WHERE h."TenantId"=tenant AND h."HolidayDate"=work_day
            ) OR EXISTS (
                SELECT 1 FROM hrm."Requests" r WHERE r."TenantId"=tenant AND r."EmployeeId"=e."Id"
                AND r."Kind" IN ('Leave','Trip') AND r."Status"='Approved' AND work_day BETWEEN r."StartDate" AND r."EndDate"
            ) THEN 1
            WHEN p.first_in IS NOT NULL AND p.last_out>p.first_in AND duration.standard_minutes>0 THEN
                round(least(1,greatest(0,duration.work_minutes/duration.standard_minutes)),2)
            ELSE 0 END
        FROM hrm."Employees" e JOIN hrm."ShiftAssignments" a
          ON a."TenantId"=tenant AND a."EmployeeId"=e."Id" AND a."WorkDate"=work_day
        JOIN hrm."ShiftDefinitions" s ON s."TenantId"=tenant AND s."Id"=a."ShiftId"
        LEFT JOIN LATERAL (
          SELECT min("PunchedAtUtc") FILTER (WHERE "Direction"='In') first_in,
                 max("PunchedAtUtc") FILTER (WHERE "Direction"='Out') last_out
          FROM hrm."Punches" WHERE "TenantId"=tenant AND "EmployeeId"=e."Id" AND "WorkDate"=work_day
        ) p ON true
        CROSS JOIN LATERAL (
          SELECT (work_day+s."StartTime") AT TIME ZONE 'Asia/Ho_Chi_Minh' starts,
            (work_day+CASE WHEN s."EndTime"<=s."StartTime" THEN 1 ELSE 0 END+s."EndTime") AT TIME ZONE 'Asia/Ho_Chi_Minh' ends
        ) shift
        CROSS JOIN LATERAL (
          SELECT extract(epoch FROM shift.ends-shift.starts)/60-s."BreakMinutes" standard_minutes,
            extract(epoch FROM
              (CASE WHEN p.last_out>=shift.ends-make_interval(mins=>s."GraceMinutes") THEN shift.ends ELSE p.last_out END) -
              (CASE WHEN p.first_in<=shift.starts+make_interval(mins=>s."GraceMinutes") THEN shift.starts ELSE p.first_in END)
            )/60-s."BreakMinutes" work_minutes
        ) duration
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
    IF NOT EXISTS (SELECT 1 FROM hrm."PayrollPeriods" WHERE "TenantId"=tenant AND "Id"=payroll AND "Status" IN ('Draft','Calculated')) THEN RETURN 0; END IF;

    -- The demo scenario uses a progressive-tax contract under the personal deduction, with no overtime.
    INSERT INTO hrm."Payslips" ("Id","TenantId","PeriodId","EmployeeId","EmployeeCode","EmployeeName","StandardDays",
        "PaidDays","BaseSalary","OvertimePay","OvertimeExempt","Gross","InsuranceBase","EmployeeInsurance","EmployerInsurance",
        "UnionFee","Tax","Net","EmployerCost","EmployeeHealth","EmployeeSocial","EmployeeUnemployment","IsInsuranceSuspended","WelfarePay")
    SELECT md5(payroll::text||':'||e."Id")::uuid,tenant,payroll,e."Id",e."EmployeeCode",e."FullName",standard,s."PaidDays",
        c."BaseSalary",0,0,a.gross,b.insurance_base,charge.social+charge.health+charge.unemployment,
        charge.employer,charge.union_fee,0,a.gross-charge.social-charge.health-charge.unemployment,
        a.gross+charge.employer+charge.union_fee,charge.health,charge.social,charge.unemployment,
        coalesce(p."Status"='Suspended',false) OR s."UnpaidDays">=14,0
    FROM hrm."Timesheets" s
    JOIN hrm."Employees" e ON e."TenantId"=tenant AND e."Id"=s."EmployeeId" AND e."IsDemo"
    JOIN hrm."Branches" branch ON branch."TenantId"=tenant AND branch."Id"=e."BranchId"
    LEFT JOIN hrm."InsuranceProfiles" p ON p."TenantId"=tenant AND p."EmployeeId"=e."Id"
    JOIN LATERAL (SELECT "BaseSalary","InsuranceSalary","TaxMethod" FROM hrm."LaborContracts" WHERE "TenantId"=tenant AND "EmployeeId"=e."Id"
        AND "ContractNumber" LIKE 'DEMO-HDC-%' AND "Status"='Active' AND "EffectiveFrom"<=month_end
        AND ("EffectiveTo" IS NULL OR "EffectiveTo">=month_end) ORDER BY "EffectiveFrom" DESC LIMIT 1) c ON true
    CROSS JOIN LATERAL (SELECT round(c."BaseSalary"*s."PaidDays"/standard,0) gross) a
    CROSS JOIN LATERAL (SELECT CASE branch."InsuranceRegion" WHEN 1 THEN rule."MinWage1" WHEN 2 THEN rule."MinWage2"
        WHEN 3 THEN rule."MinWage3" ELSE rule."MinWage4" END minimum) regional
    CROSS JOIN LATERAL (SELECT CASE WHEN p."Status"='Participating' AND s."UnpaidDays"<14 AND c."InsuranceSalary">0
        THEN greatest(regional.minimum,c."InsuranceSalary") ELSE 0 END insured) salary
    CROSS JOIN LATERAL (SELECT least(salary.insured,20*rule."ReferenceWage") insurance_base,
        least(salary.insured,20*regional.minimum) unemployment_base) b
    CROSS JOIN LATERAL (SELECT round(b.insurance_base*rule."EmployeeSocialRate") social,
        round(b.insurance_base*rule."EmployeeHealthRate") health,round(b.unemployment_base*rule."EmployeeUnemploymentRate") unemployment,
        round(b.insurance_base*rule."EmployerSocialRate")+round(b.insurance_base*rule."EmployerHealthRate")
            +round(b.unemployment_base*rule."EmployerUnemploymentRate") employer,
        round(b.insurance_base*rule."UnionRate") union_fee) charge
    WHERE s."TenantId"=tenant AND s."PeriodId"=period AND s."OvertimeHours"=0
        AND c."TaxMethod"='Progressive' AND a.gross<=rule."PersonalDeduction"
    ON CONFLICT ("Id") DO UPDATE SET "PaidDays"=excluded."PaidDays","Gross"=excluded."Gross",
      "Net"=excluded."Net","EmployerCost"=excluded."EmployerCost","InsuranceBase"=excluded."InsuranceBase",
      "EmployeeInsurance"=excluded."EmployeeInsurance","EmployerInsurance"=excluded."EmployerInsurance","UnionFee"=excluded."UnionFee",
      "EmployeeHealth"=excluded."EmployeeHealth","EmployeeSocial"=excluded."EmployeeSocial",
      "EmployeeUnemployment"=excluded."EmployeeUnemployment","IsInsuranceSuspended"=excluded."IsInsuranceSuspended";
    GET DIAGNOSTICS affected=ROW_COUNT;
    IF affected>0 THEN
        UPDATE hrm."PayrollPeriods" SET "Status"='Calculated',"Revision"="Revision"+1
        WHERE "TenantId"=tenant AND "Id"=payroll AND "Status"='Draft';
    END IF;
    RETURN affected;
END;
$$;
REVOKE EXECUTE ON FUNCTION automation.run_hrm(text,uuid,date) FROM PUBLIC,anon,authenticated;

CREATE OR REPLACE FUNCTION automation.run_hrm_leave(tenant uuid, work_day date)
RETURNS integer LANGUAGE plpgsql SET search_path=pg_catalog AS $$
DECLARE changed integer; cycle_date date; target_year integer; policy hrm."LeavePolicies"%ROWTYPE;
BEGIN
    PERFORM pg_advisory_xact_lock(hashtextextended(tenant::text||':hrm',0));
    SELECT * INTO policy FROM hrm."LeavePolicies" WHERE "TenantId"=tenant;
    cycle_date:=make_date(extract(year FROM work_day)::int,coalesce(policy."ResetMonth",1),coalesce(policy."ResetDay",1));
    IF work_day<cycle_date THEN cycle_date:=(cycle_date-interval '1 year')::date; END IF;
    target_year:=extract(year FROM cycle_date)::int;
    INSERT INTO hrm."LeaveBalances" ("Id","TenantId","EmployeeId","Year","EntitledDays","UsedDays",
        "CompensatoryEntitledDays","CompensatoryUsedDays","Revision")
    SELECT md5(tenant::text||':leave:'||e."Id"||':'||target_year)::uuid,tenant,e."Id",target_year,
        coalesce(policy."AnnualDays",12)+least(coalesce(policy."CarryoverLimit",0),
            greatest(0,coalesce(previous."EntitledDays"-previous."UsedDays",0))),0,0,0,1
    FROM hrm."Employees" e LEFT JOIN hrm."LeaveBalances" previous
      ON previous."TenantId"=tenant AND previous."EmployeeId"=e."Id" AND previous."Year"=target_year-1
    WHERE e."TenantId"=tenant AND e."Status"<>'Terminated' AND e."HireDate"<=work_day
    ON CONFLICT ("TenantId","EmployeeId","Year") DO NOTHING;
    GET DIAGNOSTICS changed=ROW_COUNT;
    RETURN changed;
END;
$$;
REVOKE EXECUTE ON FUNCTION automation.run_hrm_leave(uuid,date) FROM PUBLIC,anon,authenticated;

CREATE OR REPLACE FUNCTION automation.run_hrm_year(tenant uuid, target_year integer)
RETURNS integer LANGUAGE plpgsql SET search_path=pg_catalog AS $$
DECLARE changed integer; total integer; first_day date:=make_date(target_year,1,1);
BEGIN
    PERFORM pg_advisory_xact_lock(hashtextextended(tenant::text||':hrm',0));

    WITH months AS (
      SELECT (first_day+make_interval(months=>i))::date starts,
             (first_day+make_interval(months=>i+1))::date-1 ends FROM generate_series(0,11) i
    )
    INSERT INTO hrm."AttendancePeriods" ("Id","TenantId","StartDate","EndDate","StandardDays","Status","Revision")
    SELECT md5(tenant::text||':attendance:'||m.starts)::uuid,tenant,m.starts,m.ends,
        (SELECT count(*) FROM generate_series(0,m.ends-m.starts) n WHERE extract(isodow FROM m.starts+n)<=5),'Open',1
    FROM months m ON CONFLICT DO NOTHING;
    GET DIAGNOSTICS changed=ROW_COUNT;
    total:=changed;

    INSERT INTO hrm."PayrollPeriods" ("Id","TenantId","AttendancePeriodId","StatutoryRuleId","PayDate","Status","Revision")
    SELECT md5(tenant::text||':demo-payroll:'||a."StartDate")::uuid,tenant,a."Id",r."Id",a."EndDate"+5,'Draft',1
    FROM hrm."AttendancePeriods" a
    JOIN LATERAL (SELECT "Id" FROM hrm."StatutoryRules" WHERE "TenantId"=tenant
          AND "EffectiveFrom"<=a."EndDate"+5 AND "Name" NOT LIKE 'DEMO · %'
          ORDER BY "EffectiveFrom" DESC LIMIT 1) r ON true
    WHERE a."TenantId"=tenant AND a."StartDate">=first_day AND a."StartDate"<first_day+interval '1 year'
    ON CONFLICT ("TenantId","AttendancePeriodId") DO NOTHING;
    GET DIAGNOSTICS changed=ROW_COUNT;
    RETURN total+changed;
END;
$$;
REVOKE EXECUTE ON FUNCTION automation.run_hrm_year(uuid,integer) FROM PUBLIC,anon,authenticated;
