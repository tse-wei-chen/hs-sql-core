import test from 'node:test';
import assert from 'node:assert/strict';
import { reviewMySql } from './review-mysql.mjs';

const sourceFor = factory => ({ kind: 'function', factory, file: 'sql/item_create.cc', line: 1, name: 'TEST' });

for (const factory of ['SQL_FN_INTERNAL', 'SQL_FN_LIST_INTERNAL', 'SQL_FN_INTERNAL_V', 'SQL_FN_LIST_INTERNAL_V']) {
  test(`accepts ${factory}`, () => {
    const result = reviewMySql(['source:1'], [sourceFor(`${factory}(Item, 1)`)], []);
    assert.ok(Array.isArray(result));
    assert.ok(result.length > 0);
    assert.ok(result.every(entry => entry.role === 'internal-factory'));
  });
}

test('accepts multiple internal references', () => {
  const result = reviewMySql(['source:1', 'source:2'], [sourceFor('SQL_FN_INTERNAL(Item, 1)'), { ...sourceFor('SQL_FN_LIST_INTERNAL(Item, 1)'), line: 2 }], []);
  assert.ok(Array.isArray(result));
  assert.ok(result.length > 0);
  assert.ok(result.every(entry => entry.role === 'internal-factory'));
});

test('rejects a mixture with a public factory', () => {
  assert.equal(reviewMySql(['source:1', 'source:2'], [sourceFor('SQL_FN_INTERNAL(Item, 1)'), { ...sourceFor('SQL_FN(Item, 1)'), line: 2 }], []), undefined);
});

test('rejects a mixture with a live reference', () => {
  assert.equal(reviewMySql(['source:1', 'live:1'], [sourceFor('SQL_FN_INTERNAL(Item, 1)')], [{ line: 1, name: 'TEST' }]), undefined);
});

test('rejects missing references and missing source data', () => {
  assert.equal(reviewMySql([], [], []), undefined);
  assert.equal(reviewMySql(['source:1'], [], []), undefined);
  assert.equal(reviewMySql(['source:1', 'source:2'], [sourceFor('SQL_FN_INTERNAL(Item, 1)')], []), undefined);
});
