import assert from 'node:assert/strict';
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { providers } from './inventory.mjs';

const outcomes = new Set(['Executed','NativeError','TargetError','ParseRejected','CompileRejected']);
const cells = new Set(['number','text','boolean','binary','null']);
const input = (fixture, provider) => fixture.byProvider?.[provider] ?? fixture.sql;
const key = (source,target,id) => [source,target,id].join('/');
const add = (obj,k) => { obj[k]=(obj[k]??0)+1; };
function canonical(result, ordered) {
    assert(Number.isInteger(result.columns) && result.columns > 0);
    assert(Array.isArray(result.rows));
    const encoded=result.rows.map(row=>{
        assert.equal(row.length,result.columns);
        for (const cell of row) {
            assert(cells.has(cell.kind));
            assert(cell.kind==='null' ? cell.value===null : typeof cell.value==='string');
        }
        return JSON.stringify(row.map(c=>[c.kind,c.value]));
    });
    return [result.columns,ordered ? encoded : encoded.sort()];
}
// Matches actual source-native results with actual target execution results.
// Neither a parser rejection nor an expected rejection is a semantic pass.
export function compare(cases, observations) {
    assert(cases.length>0 && new Set(cases.map(c=>c.id)).size===cases.length);
    const sorted = new Map();
    const fixtureMap = new Map(cases.map(f=>[f.id,f]));
    const versions = {};
    for (const obs of observations) {
        const fixture=fixtureMap.get(obs.id);
        assert(fixture && providers.includes(obs.source) && providers.includes(obs.target));
        assert.equal(obs.kind, obs.source===obs.target ? 'native' : 'compiled');
        assert.equal(obs.input,input(fixture,obs.source));
        assert(typeof obs.version==='string' && obs.version.length>0);
        versions[obs.target] ??= obs.version;
        assert.equal(versions[obs.target],obs.version);
        assert(outcomes.has(obs.outcome));
        if (obs.kind==='native') assert(['Executed','NativeError'].includes(obs.outcome));
        else assert(obs.outcome!=='NativeError');
        if (obs.outcome==='Executed') {
            canonical(obs.result,fixture.ordered);
            if(obs.kind==='compiled') assert(typeof obs.rendered==='string' && obs.rendered.length>0);
        }
        const k = key(obs.source,obs.target,obs.id);
        assert(!sorted.has(k),'Duplicate observation: '+k);
        sorted.set(k,obs);
    }
    assert.equal(sorted.size,36*cases.length,'Incomplete native and translated observations');
    const results = [], native = [];
    const totals = {}, byDirection={};
    for (const source of providers) {
        for(const fixture of cases) {
            const control=sorted.get(key(source,source,fixture.id));
            assert(control, 'Missing native control');
            native.push(control);
            for (const target of providers) {
                if(source===target) continue;
                const obs=sorted.get(key(source,target,fixture.id));
                assert(obs,'Missing target observation');
                let status;
                if(control.outcome!=='Executed') status='SourceNativeError';
                else if(obs.outcome!=='Executed') status=obs.outcome;
                else status=JSON.stringify(canonical(control.result,fixture.ordered))===
                    JSON.stringify(canonical(obs.result,fixture.ordered)) ? 'Equivalent' : 'SemanticMismatch';
                add(totals,status);
                add(byDirection[source+'->'+target]??={},status);
                results.push({source,target,id:fixture.id,capability:fixture.capability,required:fixture.required,
                    ordered:fixture.ordered,status,sourceVersion:control.version,targetVersion:obs.version,
                    native:control,compiled:obs});
            }
        }
    }
    const requiredFailures=results.filter(r=>r.required && r.status!=='Equivalent');
    const semanticFailures=results.filter(r=>r.status==='SemanticMismatch' || r.status==='SourceNativeError' || r.status==='TargetError');
    return {results,native,summary:{cases:cases.length,comparisons:results.length,versions,totals,byDirection,
        requiredFailures:requiredFailures.length,semanticFailures:semanticFailures.length},
        requiredFailures,semanticFailures};
}
function main() {
    const inputDir=process.argv[2] ?? 'artifacts/cross-dialect/downloaded';
    const output=process.argv[3] ?? 'artifacts/cross-dialect/comparison';
    const cases=JSON.parse(readFileSync('tools/cross-dialect/cases.json','utf8'));
    const obs=providers.flatMap(p=>JSON.parse(readFileSync(resolve(inputDir,'cross-dialect-live-'+p,p+'.json'),'utf8')));
    const report=compare(cases,obs);
    mkdirSync(output,{recursive:true});
    for(const [name,value] of Object.entries(report)) {
        writeFileSync(resolve(output,name+'.json'),JSON.stringify(value,null,2)+'\n');
    }
    console.log(JSON.stringify(report.summary,null,2));
    if(report.requiredFailures.length || report.semanticFailures.length) {
        console.error('Live parity failed: review requiredFailures.json and semanticFailures.json.');
        process.exitCode=1;
    }
}
if(process.argv[1] && resolve(process.argv[1])===fileURLToPath(import.meta.url)) main();
