import { numeric } from '../components/Fields';
import { number } from './dates';

const fieldKey = code => 'criterion_' + code;

export const criteriaText = criteria => (criteria || [])
  .map(item => [item.code, item.title, item.weight, item.maxScore].join(' | ')).join('\n');

export function parseCriteria(raw) {
  if (!raw?.trim()) return [];
  return raw.trim().split(/\r?\n/).filter(line => line.trim()).map((line, index) => {
    const parts = line.split('|').map(text => text.trim());
    const [code, title, weight, max] = parts;
    if (parts.length !== 4 || !code || !title || !weight || !max || !Number.isFinite(Number(weight)) || !Number.isFinite(Number(max)))
      throw new Error('Kiểm tra tiêu chí ở dòng ' + (index + 1) + '.');
    return { code, title, weight: Number(weight), maxScore: Number(max) };
  });
}

export function scoreFields(criteria, label, optional = false) {
  return criteria.length
    ? criteria.map(item => ({ ...numeric(fieldKey(item.code), item.title, 0, item.maxScore, '.01'),
      hint: number(item.weight) + '% trọng số · tối đa ' + number(item.maxScore) + ' điểm' }))
    : [numeric('score', label, 0, 100, '.01', optional)];
}

export function scoreValues(breakdown) {
  return Object.fromEntries((breakdown || []).map(item => [fieldKey(item.code), item.score]));
}

export function readScores(criteria, values) {
  return criteria.map(item => ({ code: item.code, score: values[fieldKey(item.code)] }));
}
