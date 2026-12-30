import test from 'node:test';
import assert from 'node:assert/strict';
import { review } from './review.mjs';
const row={target:'B',id:'f',classification:'PotentialDirectionalGapReview',candidateSources:['A']};
const group={targets:['B'],disposition:'BoundedImplementationCandidate',reason:'scope',nextEvidence:'native control',references:[]};
const spec={groups:{f:group},references:{A:'https://example.org/a',B:'https://example.org/b'}};
test('review covers exact target/ID pairs without inventing positive execution proof',()=>{
    const {records,summary}=review([row],spec);
    assert.equal(records[0].semanticProof,'NotRun');
    assert.equal(summary.semanticPasses,0);
    assert.equal(summary.candidateRecords,1);
    assert.throws(()=>review([row,row],spec),/Duplicate/);
    assert.throws(()=>review([{...row,id:'g'}],spec),/Unreviewed/);
    assert.throws(()=>review([],spec),/Stale/);
});
