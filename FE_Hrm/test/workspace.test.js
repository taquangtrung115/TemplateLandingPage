import { describe, expect, it } from 'vitest';
import { scopeRequest, assertCurrentScope, workspaceBasename, workspaceKey } from '../src/utils/tenantScope';
import { dateRange, stepDate, vietnamDate } from '../src/utils/dates';

describe('workspace-scoped requests', () => {
  it('binds HR endpoints to the active tenant while keeping identity global', () => {
    const prefix = 'https://api.example.test';
    expect(workspaceKey('/t/minh-tam/admin')).toBe('minh-tam');
    expect(workspaceBasename('/t/minh-tam/admin')).toBe('/t/minh-tam');
    expect(scopeRequest({ url: '/admin/employees' }, 'minh-tam', 'session', prefix).baseURL).toBe(prefix + '/t/minh-tam/api/v1/hrm');
    expect(scopeRequest({ url: '/auth/login' }, 'minh-tam', '', prefix).baseURL).toBe(prefix + '/api/v1');
    expect(() => scopeRequest({ url: '/admin/employees' }, null)).toThrow();
  });

  it('rejects stale tenant or login responses and invalid paths', () => {
    const config = scopeRequest({ url: '/me/payslips' }, 'minh-tam', 'before');
    expect(() => assertCurrentScope({ config }, 'song-han', 'before')).toThrow(/đã thay đổi/);
    expect(() => assertCurrentScope({ config }, 'minh-tam', 'after')).toThrow(/đã thay đổi/);
    expect(assertCurrentScope({ config }, 'minh-tam', 'before')).toEqual({ config });
    for (const url of ['//unknown.example', '/admin/../context', '/admin/%2e%2e/context', '/admin/%2Fcontext', '/admin?q=hrm']) {
      expect(() => scopeRequest({ url }, 'minh-tam', '')).toThrow(/không hợp lệ/);
    }
  });
});

describe('calendar dates', () => {
  it('moves through months and leap days without a local-time conversion', () => {
    expect(stepDate('2028-01-31', 'month', 1)).toBe('2028-02-01');
    expect(dateRange('2028-02-28', '2028-03-01')).toEqual(['2028-02-28', '2028-02-29', '2028-03-01']);
    expect(vietnamDate(new Date('2026-11-28T17:02:00Z'))).toBe('2026-11-29');
  });
});
