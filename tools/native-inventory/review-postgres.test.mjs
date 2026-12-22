import test from 'node:test'
import assert from 'node:assert/strict'
import {reviewPostgres} from './review-postgres.mjs'

const source = (oid='1', extra={}) => ({kind:'routine',fields:{oid,proname:'helper',proargtypes:'integer',prorettype:'integer',roleHint:'operator',...extra}})
const live = (oid='1', extra={}) => ({kind:'routine',fields:{oid,proname:'helper',prokind:'f',argtypes:'integer',rettype:'integer',operator_oids:'42',...extra}})
const review = (s=[source()], l=[live()], refs=['source:1','live:1']) => reviewPostgres(refs,s,l)

for (const [hint,field] of [['operator','operator_oids'],['type-io','type_oids'],
  ['aggregate-support','aggregate_oids'],['access-method','amproc_oids']]) {
  test(`classifies ${hint} only with matching catalog links`, () => {
    const result = review([source('1',{roleHint:hint})],[live('1',{operator_oids:'', [field]:'12,34'})])
    assert.deepEqual(result,[{oid:'1',args:'integer',result:'integer',role:hint,catalogField:field,linkedOids:['12','34']}])
  })
}
test('classifies callback and internal signatures', () => {
  assert.equal(review([source('1',{prorettype:'trigger',roleHint:null})],[live('1',{rettype:'trigger'})])[0].role,'callback')
  assert.equal(review([source('1',{proargtypes:'internal',roleHint:null})],[live('1',{argtypes:'internal'})])[0].role,'internal-signature')
})
test('a mixed set of overloads remains pending', () => {
  const s=[source(),source('2',{roleHint:null})], l=[live(),live('2',{operator_oids:''})]
  assert.equal(review(s,l,['source:1','source:2','live:1','live:2']),undefined)
})
test('missing, lost, duplicate, and unmatched OIDs remain pending', () => {
  assert.equal(review([source('')],[live('')]),undefined)
  assert.equal(review([source()],[live('2')]),undefined)
  assert.equal(review([source(),source()],[live(),live('2')],['source:1','source:2','live:1','live:2']),undefined)
  assert.equal(review([source(),source('2')],[live()],['source:1','source:2','live:1']),undefined)
  assert.equal(review([source()],[live(),live('2')],['source:1','live:1','live:2']),undefined)
})
test('public callable without source hint and prefix-only names remain pending', () => {
  assert.equal(review([source('1',{roleHint:null})],[live()]),undefined)
  assert.equal(review([source('1',{proname:'pg_internal_helper',roleHint:null})],[live('1',{proname:'pg_internal_helper'})]),undefined)
  assert.equal(review([source('1',{roleHint:'operator'})],[live('1',{operator_oids:''})]),undefined)
})
test('signature mismatch, non-routine, and version drift remain pending', () => {
  assert.equal(review([source()],[live('1',{argtypes:'bigint'})]),undefined)
  assert.equal(review([source()],[live('1',{rettype:'bigint'})]),undefined)
  assert.equal(review([{...source(),kind:'function'}],[live()]),undefined)
  assert.equal(review([source()],[{...live(),kind:'function'}]),undefined)
  assert.equal(review([source()],[live('2')]),undefined)
  assert.equal(review([source()],[live('1',{proname:'changed'})]),undefined)
  assert.equal(review([source()],[live('1',{prokind:'a'})]),undefined)
})
