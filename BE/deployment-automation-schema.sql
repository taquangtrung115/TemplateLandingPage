-- Production test jobs. Install after the application's EF migrations.
CREATE EXTENSION IF NOT EXISTS pg_cron;
CREATE SCHEMA IF NOT EXISTS automation;
REVOKE ALL ON SCHEMA automation FROM PUBLIC, anon, authenticated;

CREATE TABLE IF NOT EXISTS automation.jobs (
    key text PRIMARY KEY,
    tenant_id uuid NOT NULL REFERENCES platform."Tenants"("Id") ON DELETE CASCADE,
    app_key text NOT NULL,
    title text NOT NULL,
    description text NOT NULL,
    cadence text NOT NULL CHECK (cadence IN ('daily', 'interval', 'monthly', 'annual')),
    interval_days integer NOT NULL DEFAULT 1 CHECK (interval_days BETWEEN 1 AND 30),
    month_day integer NOT NULL DEFAULT 1 CHECK (month_day BETWEEN 1 AND 28),
    local_time time NOT NULL,
    quantity integer NOT NULL DEFAULT 1 CHECK (quantity BETWEEN 1 AND 20),
    adjustable_quantity boolean NOT NULL DEFAULT false,
    enabled boolean NOT NULL DEFAULT false,
    next_run_at timestamptz NOT NULL,
    revision integer NOT NULL DEFAULT 1,
    updated_by uuid,
    updated_at timestamptz NOT NULL DEFAULT now()
);

ALTER TABLE automation.jobs DROP CONSTRAINT IF EXISTS jobs_cadence_check;
ALTER TABLE automation.jobs ADD CONSTRAINT jobs_cadence_check
    CHECK (cadence IN ('daily', 'interval', 'monthly', 'annual'));

ALTER TABLE automation.jobs ADD COLUMN IF NOT EXISTS requested_at timestamptz;
ALTER TABLE automation.jobs ADD COLUMN IF NOT EXISTS requested_for date;
ALTER TABLE automation.jobs ADD COLUMN IF NOT EXISTS requested_by uuid;

CREATE TABLE IF NOT EXISTS automation.runs (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    job_key text NOT NULL REFERENCES automation.jobs(key) ON DELETE CASCADE,
    scheduled_at timestamptz NOT NULL,
    started_at timestamptz NOT NULL DEFAULT clock_timestamp(),
    finished_at timestamptz,
    status text NOT NULL CHECK (status IN ('running','succeeded','skipped','failed')),
    affected integer,
    detail text,
    UNIQUE (job_key, scheduled_at)
);

ALTER TABLE automation.runs ADD COLUMN IF NOT EXISTS work_day date;
ALTER TABLE automation.runs ADD COLUMN IF NOT EXISTS requested_by uuid;

CREATE OR REPLACE FUNCTION automation.next_run(
    cadence text, interval_days integer, month_day integer, local_time time,
    after_time timestamptz, rescheduled boolean DEFAULT false
) RETURNS timestamptz LANGUAGE sql STABLE SET search_path = pg_catalog AS $$
    WITH local_clock AS (SELECT after_time AT TIME ZONE 'Asia/Ho_Chi_Minh' AS local_now),
    candidates AS (
      SELECT local_now,
        CASE WHEN cadence='annual' THEN date_trunc('year',local_now)::date + (month_day-1) + local_time
             WHEN cadence='monthly' THEN date_trunc('month',local_now)::date + (month_day-1) + local_time
             ELSE local_now::date + local_time END AS candidate
      FROM local_clock
    )
    SELECT (CASE WHEN candidate > local_now THEN candidate
                 WHEN cadence='annual' THEN candidate + interval '1 year'
                 WHEN cadence='monthly' THEN candidate + interval '1 month'
                 WHEN rescheduled THEN candidate + interval '1 day'
                 ELSE candidate + make_interval(days => interval_days) END)
           AT TIME ZONE 'Asia/Ho_Chi_Minh'
    FROM candidates;
$$;

CREATE OR REPLACE FUNCTION automation.get_jobs() RETURNS jsonb
LANGUAGE sql STABLE SET search_path = pg_catalog AS $$
    SELECT coalesce(jsonb_agg(jsonb_build_object(
        'key', j.key, 'appKey', j.app_key, 'title', j.title, 'description', j.description,
        'cadence', j.cadence, 'intervalDays', j.interval_days, 'monthDay', j.month_day,
        'localTime', to_char(j.local_time, 'HH24:MI'), 'quantity', j.quantity,
        'adjustableQuantity', j.adjustable_quantity, 'enabled', j.enabled,
        'nextRunAt', CASE WHEN j.enabled THEN j.next_run_at END, 'revision', j.revision,
        'requestedFor', CASE WHEN j.enabled THEN j.requested_for END,
        'runs', coalesce(history.runs, '[]'::jsonb)
    ) ORDER BY j.app_key,j.title),'[]'::jsonb)
    FROM automation.jobs j
    LEFT JOIN LATERAL (
        SELECT jsonb_agg(jsonb_build_object('status', r.status, 'startedAt', r.started_at,
            'affected', r.affected, 'detail', r.detail, 'workDay', r.work_day,
            'isManual', r.requested_by IS NOT NULL) ORDER BY r.id DESC) runs
        FROM (SELECT * FROM automation.runs WHERE job_key=j.key ORDER BY id DESC LIMIT 5) r
    ) history ON true;
$$;

CREATE OR REPLACE FUNCTION automation.update_job(
    job_key text, expected_revision integer, is_enabled boolean, run_time time,
    run_interval integer, run_day integer, amount integer, actor uuid
) RETURNS boolean LANGUAGE plpgsql SET search_path = pg_catalog AS $$
BEGIN
    UPDATE automation.jobs j
       SET enabled=is_enabled,
           local_time=run_time,
           interval_days=CASE WHEN j.cadence='interval' THEN run_interval ELSE j.interval_days END,
           month_day=CASE WHEN j.cadence IN ('monthly','annual') THEN run_day ELSE j.month_day END,
           quantity=CASE WHEN j.adjustable_quantity THEN amount ELSE j.quantity END,
           revision=j.revision+1, updated_at=now(), updated_by=actor,
           requested_at=CASE WHEN is_enabled THEN j.requested_at END,
           requested_for=CASE WHEN is_enabled THEN j.requested_for END,
           requested_by=CASE WHEN is_enabled THEN j.requested_by END,
           next_run_at=CASE
               WHEN j.enabled AND j.local_time=run_time AND
                   (j.cadence<>'interval' OR j.interval_days=run_interval) AND
                   (j.cadence NOT IN ('monthly','annual') OR j.month_day=run_day) THEN j.next_run_at
               ELSE automation.next_run(j.cadence,run_interval,run_day,run_time,now(),true)
           END
     WHERE j.key=job_key AND j.revision=expected_revision
       AND run_time<time '24:00' AND run_interval BETWEEN 1 AND 30
       AND run_day BETWEEN 1 AND 28 AND amount BETWEEN 1 AND 20;
    RETURN FOUND;
END;
$$;

CREATE OR REPLACE FUNCTION automation.request_job_run(job_key text, work_day date, actor uuid)
RETURNS boolean LANGUAGE plpgsql SET search_path=pg_catalog AS $$
DECLARE today date:=(clock_timestamp() AT TIME ZONE 'Asia/Ho_Chi_Minh')::date;
BEGIN
    UPDATE automation.jobs j SET requested_at=clock_timestamp(), requested_for=coalesce(work_day,today), requested_by=actor
    WHERE j.key=job_key AND j.enabled AND j.requested_at IS NULL
      AND coalesce(work_day,today) BETWEEN today-90 AND today;
    RETURN FOUND;
END;
$$;

REVOKE EXECUTE ON ALL FUNCTIONS IN SCHEMA automation FROM PUBLIC, anon, authenticated;
