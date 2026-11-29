-- Historical fixtures for testing. Keep existing dates and all current effective rules.
DO $seed$
DECLARE target uuid;
BEGIN
    SELECT "Id" INTO STRICT target FROM platform."Tenants" WHERE "Key"='personal' AND "IsActive";
    INSERT INTO hrm."Holidays" ("Id","TenantId","HolidayDate","Name","Revision")
    SELECT md5('personal-demo-holiday-2024:'||d)::uuid,target,d,'DEMO · Ngày nghỉ kiểm thử '||to_char(d,'DD/MM/YYYY'),1
    FROM (SELECT date '2024-01-01'+14*i AS d FROM generate_series(0,18) i) dates
    ON CONFLICT DO NOTHING;

    INSERT INTO hrm."StatutoryRules" ("Id","TenantId","EffectiveFrom","Name","ReferenceWage","MinWage1","MinWage2","MinWage3",
        "MinWage4","PersonalDeduction","DependentDeduction","FlatTaxThreshold","EmployeeSocialRate","EmployeeHealthRate",
        "EmployeeUnemploymentRate","EmployerSocialRate","EmployerHealthRate","EmployerUnemploymentRate","UnionRate","PitBrackets","Revision")
    SELECT md5('personal-demo-statutory:'||i)::uuid,target,(date '2024-01-01'+(i-1)*interval '1 month')::date,
        'DEMO · Tham số kiểm thử '||i,r."ReferenceWage",r."MinWage1",r."MinWage2",r."MinWage3",r."MinWage4",r."PersonalDeduction",
        r."DependentDeduction",r."FlatTaxThreshold",r."EmployeeSocialRate",r."EmployeeHealthRate",r."EmployeeUnemploymentRate",
        r."EmployerSocialRate",r."EmployerHealthRate",r."EmployerUnemploymentRate",r."UnionRate",r."PitBrackets",1
    FROM generate_series(1,17) i CROSS JOIN LATERAL (
        SELECT * FROM hrm."StatutoryRules" WHERE "TenantId"=target AND "EffectiveFrom"=date '2025-07-01' LIMIT 1
    ) r ON CONFLICT DO NOTHING;
END;
$seed$;
