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
    ],
    [
        "window.exclude",
        {
            "description": "Numeric COUNT, MIN and MAX on reviewed peer frames with empty and duplicate peers, CURRENT ROW, GROUP and TIES",
            "fixtures": [
                "candidate-exclude-none",
                "candidate-exclude-current",
                "candidate-exclude-all-group",
                "candidate-exclude-all-rows-group",
                "candidate-exclude-all-ties",
                "candidate-exclude-all-rows-ties",
                "candidate-exclude-all-current-row",
                "candidate-exclude-all-rows-current-row",
                "candidate-exclude-nonnull-group",
                "candidate-exclude-nonnull-rows-group",
                "candidate-exclude-nonnull-ties",
                "candidate-exclude-nonnull-rows-ties",
                "candidate-exclude-nonnull-current-row",
                "candidate-exclude-nonnull-rows-current-row",
                "candidate-exclude-current-empty",
                "candidate-exclude-current-row-previous",
                "candidate-exclude-current-row-both",
                "candidate-exclude-current-row-next",
                "candidate-exclude-current-row-prior-only",
                "candidate-exclude-current-row-next-only",
                "candidate-exclude-current-row-partition-null",
                "candidate-exclude-group-previous",
                "candidate-exclude-group-both",
                "candidate-exclude-group-next",
                "candidate-exclude-group-prior-only",
                "candidate-exclude-group-next-only",
                "candidate-exclude-group-partition-null",
                "candidate-exclude-group-singleton",
                "candidate-exclude-ties-previous",
                "candidate-exclude-ties-both",
                "candidate-exclude-ties-next",
                "candidate-exclude-ties-prior-only",
                "candidate-exclude-ties-next-only",
                "candidate-exclude-ties-partition-null",
                "candidate-exclude-ties-singleton",
                "candidate-exclude-ranked-none",
                "candidate-exclude-min-endpoint",
                "candidate-exclude-max-endpoint",
                "candidate-extrema-min-group-interior",
                "candidate-extrema-min-group-duplicates",
                "candidate-extrema-min-group-empty",
                "candidate-extrema-min-group-peers",
                "candidate-extrema-min-group-unbounded",
                "candidate-extrema-min-group-prefix",
                "candidate-extrema-min-group-suffix",
                "candidate-extrema-min-ties-interior",
                "candidate-extrema-min-ties-duplicates",
                "candidate-extrema-min-ties-empty",
                "candidate-extrema-min-ties-peers",
                "candidate-extrema-min-ties-unbounded",
                "candidate-extrema-min-ties-prefix",
                "candidate-extrema-min-ties-suffix",
                "candidate-extrema-max-group-interior",
                "candidate-extrema-max-group-duplicates",
                "candidate-extrema-max-group-empty",
                "candidate-extrema-max-group-peers",
                "candidate-extrema-max-group-unbounded",
                "candidate-extrema-max-group-prefix",
                "candidate-extrema-max-group-suffix",
                "candidate-extrema-max-ties-interior",
                "candidate-extrema-max-ties-duplicates",
                "candidate-extrema-max-ties-empty",
                "candidate-extrema-max-ties-peers",
                "candidate-extrema-max-ties-unbounded",
                "candidate-extrema-max-ties-prefix",
                "candidate-extrema-max-ties-suffix",
                "candidate-extrema-min-row-interior",
                "candidate-extrema-min-row-duplicates",
                "candidate-extrema-min-row-empty",
                "candidate-extrema-min-row-peers",
                "candidate-extrema-min-row-unbounded",
                "candidate-extrema-min-row-prefix",
                "candidate-extrema-min-row-suffix",
                "candidate-extrema-max-row-interior",
                "candidate-extrema-max-row-duplicates",
                "candidate-extrema-max-row-empty",
                "candidate-extrema-max-row-peers",
                "candidate-extrema-max-row-unbounded",
                "candidate-extrema-max-row-prefix",
                "candidate-extrema-max-row-suffix",
                "candidate-extrema-min-row-duplicate-values",
                "candidate-extrema-min-row-null-values",
                "candidate-extrema-max-row-duplicate-values",
                "candidate-extrema-max-row-null-values"
            ],
            "sha256": "5ec1b89956a35a26be2ecc5be91a2d8460bbe8d2664ff6651d7a66e3ff1f5152"
        }
    ],
    [
        "function.nth_value",
        {
            "description": "Numeric default NULL treatment, missing rows, tied ordering and clipped moving ROWS and peer frames",
            "fixtures": [
                "candidate-nth-first",
                "candidate-nth-second",
                "candidate-nth-out-of-range",
                "candidate-nth-moving-0-asc",
                "candidate-nth-moving-0-desc",
                "candidate-nth-moving-1-asc",
                "candidate-nth-moving-1-desc",
                "candidate-nth-moving-2-asc",
                "candidate-nth-moving-2-desc",
                "candidate-nth-moving-3-asc",
                "candidate-nth-moving-3-desc",
                "candidate-nth-moving-4-asc",
                "candidate-nth-moving-4-desc",
                "candidate-nth-moving-5-asc",
                "candidate-nth-moving-5-desc",
                "candidate-nth-moving-6-asc",
                "candidate-nth-moving-6-desc",
                "candidate-nth-moving-7-asc",
                "candidate-nth-moving-7-desc",
                "candidate-nth-moving-8-asc",
                "candidate-nth-moving-8-desc",
                "candidate-nth-moving-9-asc",
                "candidate-nth-moving-9-desc",
                "candidate-nth-peer-0-ASC-1",
                "candidate-nth-peer-0-ASC-2",
                "candidate-nth-peer-0-ASC-3",
                "candidate-nth-peer-0-DESC-1",
                "candidate-nth-peer-0-DESC-2",
                "candidate-nth-peer-0-DESC-3",
                "candidate-nth-peer-1-ASC-1",
                "candidate-nth-peer-1-ASC-2",
                "candidate-nth-peer-1-ASC-3",
                "candidate-nth-peer-1-DESC-1",
                "candidate-nth-peer-1-DESC-2",
                "candidate-nth-peer-1-DESC-3",
                "candidate-nth-peer-2-ASC-1",
                "candidate-nth-peer-2-ASC-2",
                "candidate-nth-peer-2-ASC-3",
                "candidate-nth-peer-2-DESC-1",
                "candidate-nth-peer-2-DESC-2",
                "candidate-nth-peer-2-DESC-3",
                "candidate-nth-peer-3-ASC-1",
                "candidate-nth-peer-3-ASC-2",
                "candidate-nth-peer-3-ASC-3",
                "candidate-nth-peer-3-DESC-1",
                "candidate-nth-peer-3-DESC-2",
                "candidate-nth-peer-3-DESC-3",
                "candidate-nth-peer-4-ASC-1",
                "candidate-nth-peer-4-ASC-2",
                "candidate-nth-peer-4-ASC-3",
                "candidate-nth-peer-4-DESC-1",
                "candidate-nth-peer-4-DESC-2",
                "candidate-nth-peer-4-DESC-3",
                "candidate-nth-peer-5-ASC-1",
                "candidate-nth-peer-5-ASC-2",
                "candidate-nth-peer-5-ASC-3",
                "candidate-nth-peer-5-DESC-1",
                "candidate-nth-peer-5-DESC-2",
                "candidate-nth-peer-5-DESC-3"
            ],
            "sha256": "b507cbae095b94f5d60fe26223a9f980606d569dc395aa2e934166b5f7e332fa"
        }
    ],
    [
        "expression.boolean_select",
        {
            "description": "Numeric comparison, equality and IS NULL mapped to SQL Server BIT with checked driver transports and three-valued output",
            "fixtures": [
                "candidate-boolean-comparison",
                "candidate-boolean-equality",
                "candidate-boolean-is-null"
            ],
            "sha256": "d35c85e4e8171da81b91f17fee2c0a4204be39fe32e8a58b0975c8586ee9459a"
        }
    ],
    [
        "select.recursive_cte",
        {
            "description": "Single integer UNION ALL series with unit increment, finite upper bound, and depths 1, 5 and 100; cycles impossible within this shape",
            "fixtures": [
                "candidate-series-1",
                "candidate-series-5",
                "candidate-series-100"
            ],
            "sha256": "f65a85b36bdcae5fd8703f8a4457582ec6b984cf68387c681e14ba9946368772"
        }
    ]
]);

// Independent of cross-provider equality: both sides must expose the
// expected logical domain and produce the entire known fixture result.
function verifyDomain(capability, id, observation) {
    const {driverTypes, rows} = observation.result;
    const provider = observation.target;
    if (capability==='expression.boolean_select') {
        const type = driverTypes?.[1];
        const numeric = provider==='MySQL' || provider==='Sqlite';
        if (numeric ? type!=='System.Int64' : type!=='System.Boolean') return false;
        const expected = id==='candidate-boolean-is-null'
            ? ['false','true','false','false','false','false']
            : ['true',null,'true','false','false','false'];
        return rows.length===expected.length && rows.every(([key,cell],i)=>
            key.kind==='number' && key.value===String(i+1)
            && cell.kind===(expected[i]===null?'null':'boolean') && cell.value===expected[i]);
    }
    if (capability==='select.recursive_cte') {
        const n = Number(id.slice('candidate-series-'.length));
        if (![1,5,100].includes(n) || rows.length!==n || driverTypes?.length!==1
            || driverTypes[0]!==({MySQL:'System.Int64',Sqlite:'System.Int64',Postgres:'System.Int32',Firebird:'System.Int32',MsSqlServer:'System.Int32',Oracle:'System.Decimal'})[provider]) return false;
        const values = new Set(rows.map(([v])=>v.kind==='number' ? v.value : null));
        return Array.from({length:n},(_,index)=>String(index+1)).every(v=>values.has(v));
    }
    return true;
}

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
            if (!verifyDomain(row.id,id,result.native) || !verifyDomain(row.id,id,result.compiled)) return false;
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
