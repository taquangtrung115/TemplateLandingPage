import { expect, test } from '@playwright/test';
import { api, phone, provision, vietnamDateIn } from '../../../fixtures/workspace.js';

test('HRM submits an application for a published job and saves it in the recruiting queue', async ({ page, request }) => {
  const workspace = await provision(request, ['hrm']);
  const endpoint = workspace.endpoint('hrm');
  const { branches, departments } = await api(request, endpoint + '/admin/org', { token: workspace.token });
  const candidate = 'Browser Candidate';
  await api(request, endpoint + '/admin/recruitment/jobs', {
    method: 'POST', token: workspace.token,
    data: {
      slug: 'browser-specialist', title: 'Browser HR Specialist', description: 'Coordinate recruiting.',
      branchId: branches[0].id, departmentId: departments[0].id, status: 'Published', deadline: vietnamDateIn(20),
    },
  });
  await page.goto(workspace.url(5181, '/careers'), { waitUntil: 'domcontentloaded' });
  await page.getByRole('link', { name: /Browser HR Specialist/ }).click();
  await page.getByRole('button', { name: 'Nộp hồ sơ' }).click();
  const application = page.getByRole('dialog', { name: 'Ứng tuyển Browser HR Specialist' });
  await application.getByRole('textbox', { name: 'Họ và tên', exact: true }).fill(candidate);
  await application.getByRole('textbox', { name: 'Email', exact: true }).fill('candidate@example.test');
  await application.getByRole('textbox', { name: 'Số điện thoại', exact: true }).fill(phone);
  await application.getByRole('textbox', { name: 'Liên kết CV', exact: true }).fill('https://example.test/cv');
  await application.getByRole('button', { name: 'Gửi hồ sơ' }).click();
  await expect(page.getByRole('status')).toHaveText('Đã nhận hồ sơ ứng tuyển cho vị trí Browser HR Specialist.');
  const queue = await api(request, endpoint + '/admin/recruitment/applications', { token: workspace.token });
  expect(queue).toContainEqual(expect.objectContaining({ fullName: candidate, email: 'candidate@example.test' }));
});
