import { describe, expect, it } from 'vitest';
import { criteriaText, parseCriteria, readScores, scoreValues } from '../../src/utils/appraisal-scorecard';

describe('Weighted appraisal scorecard', () => {
  it('round-trips the configured criteria and edits scores in the criteria order', () => {
    const criteria = parseCriteria('QUALITY | Chất lượng | 60 | 5\r\nDELIVERY | Tiến độ | 40 | 10');
    expect(parseCriteria(criteriaText(criteria))).toEqual(criteria);
    expect(readScores(criteria, scoreValues([{ code: 'DELIVERY', score: 0 }, { code: 'QUALITY', score: 4.5 }])))
      .toEqual([{ code: 'QUALITY', score: 4.5 }, { code: 'DELIVERY', score: 0 }]);
  });

  it('reports the invalid row before the form sends the scorecard', () => {
    expect(() => parseCriteria('QUALITY | Chất lượng | 60 | 5\nDELIVERY | Tiến độ | Infinity | 10'))
      .toThrow('Kiểm tra tiêu chí ở dòng 2.');
  });
});
