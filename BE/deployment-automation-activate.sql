-- Activate after the API and management UI are available. Reapplying preserves admin settings.
UPDATE automation.jobs
SET enabled=true, revision=revision+1,
    next_run_at=automation.next_run(cadence,interval_days,month_day,local_time,now(),true)
WHERE revision=1 AND updated_by IS NULL AND NOT enabled;

SELECT cron.schedule('oneportal-test-data', '*/5 * * * *', 'SELECT automation.tick();');
