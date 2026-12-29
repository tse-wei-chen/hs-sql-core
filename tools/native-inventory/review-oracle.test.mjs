import test from 'node:test'
import assert from 'node:assert/strict'
import {reviewOracle} from './review-oracle.mjs'

const row = {provider: 'Oracle', version: '23.26.3.0.0', kind: 'function',
  fields: {FUNC_ID:'10', NAME:'OPTTAD', MINARGS:'2', MAXARGS:'0', DATATYPE:'NUMERIC',
    ANALYTIC:'NO', AGGREGATE:'NO', DISP_TYPE:'ARITHMATIC', DESCR:'+'}}

test('retains the observed operator spelling and reference', () => {
  const [decision] = reviewOracle(['live:1'], [row])
  assert.equal(decision.DESCR, '+')
  assert.equal(decision.ref, 'live:1')
})

test('additional overloads, source evidence and catalog drift remain pending', () => {
  for (const refs of [[], ['source:1'], ['live:1','live:2'], ['live:0'], ['live:2']])
    assert.equal(reviewOracle(refs, [row]), undefined)
  for (const key of Object.keys(row.fields))
    assert.equal(reviewOracle(['live:1'], [{...row, fields:{...row.fields,[key]:'changed'}}]), undefined)
  assert.equal(reviewOracle(['live:1'], [{...row,version:'24.0'}]), undefined)
})
