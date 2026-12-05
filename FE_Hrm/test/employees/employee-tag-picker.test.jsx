import { fireEvent, render, screen } from '@testing-library/react';
import { useState } from 'react';
import { expect, test } from 'vitest';
import EmployeeTagPicker from '../../src/components/EmployeeTagPicker';

const employees = [
  { id: 'employee-1', fullName: 'Nguyễn An', employeeCode: 'NV-001' },
  { id: 'employee-2', fullName: 'Nguyễn An', employeeCode: 'NV-002' },
];

function Fixture() {
  const [value, setValue] = useState([]);
  return <EmployeeTagPicker label="Nhân viên" employees={employees} value={value} onChange={setValue} multiple required />;
}

test('selects people by employee code and keeps selections as removable tags', () => {
  render(<Fixture />);
  const input = screen.getByRole('combobox', { name: 'Nhân viên' });
  expect(input.checkValidity()).toBe(false);
  fireEvent.change(input, { target: { value: 'NV-002' } });
  expect(screen.getAllByRole('option')).toHaveLength(1);
  fireEvent.keyDown(input, { key: 'Enter' });
  expect(input.checkValidity()).toBe(true);
  expect(screen.getByRole('button', { name: 'Bỏ chọn Nguyễn An' }).closest('.employee-picker-tag').textContent).toContain('NV-002');

  fireEvent.change(input, { target: { value: 'nguyen an' } });
  expect(screen.getAllByRole('option')).toHaveLength(1);
  fireEvent.click(screen.getByRole('option'));
  expect(screen.getAllByRole('button', { name: 'Bỏ chọn Nguyễn An' })).toHaveLength(2);

  fireEvent.keyDown(input, { key: 'Backspace' });
  fireEvent.click(screen.getByRole('button', { name: 'Bỏ chọn Nguyễn An' }));
  expect(input.checkValidity()).toBe(false);
});
