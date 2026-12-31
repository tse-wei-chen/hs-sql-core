import assert from 'node:assert/strict';
import { readFileSync, writeFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { createHash } from 'node:crypto';
import { fileURLToPath } from 'node:url';
import { compare, fixtureDirections } from './compare.mjs';

// A single partial fixture never establishes a contract. Pin the reviewed
// compositions (including SQL, comparison domains, ordering and directions).
// Changes require review; unknown compositions remain incomplete.
const contracts = new Map([
    [
        "join.full",
        {
            "description": "Numeric equality, duplicate multiplicity and unmatched rows on both sides including NULL keys",
            "fixtures": [
                "candidate-full-join-null-duplicate",
                "candidate-full-join-partition",
                "candidate-full-join-unmatched"
            ],
            "sha256": "0901a48f7e4eff676dd39e979ef802265a8cd8ff602738951dfe0f9692a64018"
        }
    ],
    [
        "set.except_all",
        {
            "description": "Numeric bag subtraction with NULLs, unequal counts, multiple columns, empty and disjoint inputs",
            "fixtures": [
                "candidate-except-all-duplicates-null",
                "candidate-except-all-right-more",
                "candidate-except-all-identical",
                "candidate-except-all-disjoint",
                "candidate-except-all-multi-column",
                "candidate-except-all-empty-right",
                "candidate-except-all-empty-left"
            ],
            "sha256": "5191c1484ae52f886dade6dfd89629aaafb52a199cac691dbf5292219b956a5e"
        }
    ],
    [
        "set.intersect_all",
        {
            "description": "Numeric bag intersection with NULLs, unequal counts, multiple columns, empty and disjoint inputs",
            "fixtures": [
                "candidate-intersect-all-duplicates-null",
                "candidate-intersect-all-right-more",
                "candidate-intersect-all-identical",
                "candidate-intersect-all-disjoint",
                "candidate-intersect-all-multi-column",
                "candidate-intersect-all-empty-right",
                "candidate-intersect-all-empty-left"
            ],
            "sha256": "5b4f3951b1b28a01efd7511854f9fcf422291dde40d15895ed03ef1e601e3f71"
        }
    ],
    [
        "select.distinct_on",
        {
            "description": "Ordered numeric partitions with visible id tie-break, composite and nullable keys and explicit/default NULL placement",
            "fixtures": [
                "candidate-distinct-on-null-default-desc",
                "candidate-distinct-on-null-explicit-last",
                "candidate-distinct-on-nullable-key",
                "candidate-distinct-on-composite-key",
                "candidate-distinct-on-empty"
            ],
            "sha256": "83c8800cb2a76606c97b1f2706b4b4fd4e9474c5012c65bcc051670e50cd14b3"
        }
    ],
    [
        "select.fetch_with_ties",
        {
            "description": "Numeric ordered peers with offset, empty input, boundary expansion and provider-specific zero fetch",
            "fixtures": [
                "candidate-fetch-ties-duplicates",
                "candidate-fetch-ties-zero",
                "candidate-fetch-ties-empty",
                "candidate-fetch-ties-all",
                "candidate-offset-ties-0",
                "candidate-offset-ties-1",
                "candidate-offset-ties-2",
                "candidate-offset-ties-3",
                "candidate-offset-ties-4",
                "candidate-offset-ties-5",
                "candidate-offset-ties-6",
                "candidate-offset-zero-2",
                "candidate-offset-zero-3",
                "candidate-offset-zero-4",
                "candidate-offset-zero-6"
            ],
            "sha256": "34c64daff251ae8490f87a6376399f5e204871d23dbb212a269ff79dc679a52c"
        }
    ]
]);

function provesComposition(row, cases, observations, digest) {
    const contract = contracts.get(row.id);
    if (!contract) return false;
    const fixtures = cases.filter(c=>c.capability===row.id);
    if (digest(fixtures)!==contract.sha256) return false;
    for (const id of contract.fixtures) {
        const fixture = fixtures.find(f=>f.id===id);
        if (!fixture) return false;
        for (const source of row.candidateSources) {
            const target = row.target;
            if (!fixture.directions.some(d=>d.source===source && d.target===target)) return false;
            const result = observations.get(JSON.stringify([id,source,target]));
            if (!result?.native?.result || !result.compiled?.result || !result.compiled.rendered?.trim()) return false;
            const single = {...fixture,directions:[{source,target}]};
            const checked = compare([single],[result.native,result.compiled]);
            if (checked.results.length!==1 || checked.results[0].status!=='Equivalent') return false;
        }
    }
    return true;
}

// Use the immutable PR #91 queue, not the changing current matrix: removing
// a rejection must never shrink the 82-item proof denominator.
export function candidateProof(queue, cases, report) {
    assert.equal(queue.length,82,'PR #91 candidate denominator');
    const digest=value=>createHash('sha256').update(JSON.stringify(value)).digest('hex');
    assert.equal(digest(queue),'58de298b0713a50140f6d3b980347ee6683710be851f6ebd22fef474fe02b9d0',
        'PR #91 candidate identities or source sets changed');
    const baseline=cases.filter(c=>!c.directions);
    assert.equal(baseline.length,21,'PR #91 regression fixture count changed');
    assert.equal(digest(baseline),'8b42f9cded664371a19355112147e9da88a9a63c629c96378501e3bffa49f7f5',
        'PR #91 regression fixtures changed');
    const key=(id,target)=>JSON.stringify([id,target]);
    const items=new Map(queue.map(row=>[key(row.id,row.target),{...row,fixtures:[]}]));
    assert.equal(items.size,82,'Duplicated PR #91 candidate');
    const observations=new Map();
    for(const row of report.results) {
        const k=JSON.stringify([row.id,row.source,row.target]);
        assert(!observations.has(k),'Repeated comparison result: '+k);
        observations.set(k,row);
    }
    for(const fixture of cases.filter(c=>c.directions)) {
        assert.equal(fixture.required,true,'Candidate fixtures must be required');
        for(const {source,target} of fixtureDirections(fixture)) {
            const item=items.get(key(fixture.capability,target));
            assert(item,'Directed fixture not in the PR #91 queue');
            assert(item.candidateSources.includes(source),'Source outside reviewed candidate set');
            const result=observations.get(JSON.stringify([fixture.id,source,target]));
            const equivalent=result?.status==='Equivalent' && result.capability===fixture.capability
              && result.native?.outcome==='Executed' && result.compiled?.outcome==='Executed';
            item.fixtures.push({id:fixture.id,source,partialCandidateScope:fixture.partialCandidateScope===true,status:equivalent?'Equivalent':result?.status==='Equivalent'?'InvalidEvidence':result?.status??'NotRun'});
        }
    }
    const records=[...items.values()].map(row=>{
        const coveredSources=new Set(row.fixtures.map(f=>f.source));
        const missingSources=row.candidateSources.filter(s=>!coveredSources.has(s));
        const status=row.fixtures.length===0?'MissingFixture':
            row.fixtures.some(f=>f.status==='NotRun')?'NotRun':
            row.fixtures.some(f=>f.status!=='Equivalent')?'Failed':
            missingSources.length?'MissingSource':
            (contracts.has(row.id) || row.fixtures.some(f=>f.partialCandidateScope))
                && !provesComposition(row,cases,observations,digest)?'IncompleteScope':'Equivalent';
        return {...row,missingSources,status,reviewedScope:contracts.get(row.id)?.description};
    });
    const passed=records.filter(r=>r.status==='Equivalent').length;
    return {total:82,passed,remaining:82-passed,records};
}
if(process.argv[1] && resolve(process.argv[1])===fileURLToPath(import.meta.url)) {
    const queue=JSON.parse(readFileSync('tools/cross-dialect/candidate-baseline.json','utf8'));
    const cases=JSON.parse(readFileSync('tools/cross-dialect/cases.json','utf8'));
    const path=process.argv[2]??'artifacts/cross-dialect/comparison/results.json';
    const report=candidateProof(queue,cases,{results:JSON.parse(readFileSync(path,'utf8'))});
    writeFileSync(resolve(path,'../candidate-proof.json'),JSON.stringify(report,null,2)+'\n');
    console.log(JSON.stringify({total:report.total,passed:report.passed,remaining:report.remaining}));
    if(report.remaining) process.exitCode=1;
}
