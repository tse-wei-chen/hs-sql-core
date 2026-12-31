import assert from 'node:assert/strict';
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { providers } from './inventory.mjs';

const outcomes = new Set(['Executed','NativeError','TargetError','ParseRejected','CompileRejected']);
const cells = new Set(['number','text','boolean','binary','date','timestamp','null']);
const input = (fixture, provider) => fixture.byProvider?.[provider] ?? fixture.sql;
const key = (source,target,id) => [source,target,id].join('/');
const add = (obj,k) => { obj[k]=(obj[k]??0)+1; };
// The legacy corpus still defaults to all 30 directions. A directed fixture
// must specify an exact source/target pair and cannot use a synthetic native control.
export function fixtureDirections(fixture) {
    const directions=fixture.directions ?? providers.flatMap(source=>
        providers.filter(target=>target!==source).map(target=>({source,target})));
    assert(Array.isArray(directions) && directions.length>0,'No directions: '+fixture.id);
    const keys=new Set();
    for(const {source,target} of directions) {
        assert(providers.includes(source) && providers.includes(target) && source!==target,
            'Invalid direction: '+fixture.id);
        const k=key(source,target,fixture.id);
        assert(!keys.has(k),'Duplicate direction: '+k);
        keys.add(k);
        if(fixture.directions) assert(typeof fixture.byProvider?.[source]==='string' &&
            fixture.byProvider[source].trim().length>0,'Missing explicit native SQL: '+k);
    }
    return directions;
}

function canonical(result, ordered, dateColumns = [], timestampColumns = [], booleanColumns = []) {
    assert(Number.isInteger(result.columns) && result.columns > 0);
    assert(Array.isArray(result.rows));
    assert(Array.isArray(dateColumns) && new Set(dateColumns).size===dateColumns.length
        && dateColumns.every(c=>Number.isInteger(c) && c>=0 && c<result.columns),'Invalid date result domain');
    assert(Array.isArray(timestampColumns) && new Set([...dateColumns,...timestampColumns]).size===dateColumns.length+timestampColumns.length
        && timestampColumns.every(c=>Number.isInteger(c) && c>=0 && c<result.columns),'Invalid timestamp result domain');
    assert(Array.isArray(booleanColumns) && new Set([...dateColumns,...timestampColumns,...booleanColumns]).size===dateColumns.length+timestampColumns.length+booleanColumns.length
        && booleanColumns.every(c=>Number.isInteger(c) && c>=0 && c<result.columns),'Invalid Boolean result domain');
    const encoded=result.rows.map(row=>{
        assert.equal(row.length,result.columns);
        for (const [column,cell] of row.entries()) {
            assert(cells.has(cell.kind));
            assert(cell.kind==='null' ? cell.value===null : typeof cell.value==='string');
            if(cell.kind!=='null') {
                assert.equal(cell.kind==='date',dateColumns.includes(column),'Incorrect date result domain');
                assert.equal(cell.kind==='timestamp',timestampColumns.includes(column),'Incorrect timestamp result domain');
                if(booleanColumns.includes(column)) assert(cell.kind==='boolean' && ['true','false'].includes(cell.value),'Incorrect Boolean result domain');
            }
            if(cell.kind==='date') {
                assert(/^\d{4}-\d{2}-\d{2}$/.test(cell.value) && !cell.value.startsWith('0000-'),'Invalid date');
                const stamp=new Date(cell.value+'T00:00:00.000Z');
                assert(Number.isFinite(stamp.valueOf()) && stamp.toISOString().slice(0,10)===cell.value,'Invalid calendar date');
            }
            if(cell.kind==='timestamp') {
                assert(/^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}$/.test(cell.value) && !cell.value.startsWith('0000-'),'Invalid local timestamp');
                const stamp=new Date(cell.value.replace(' ','T')+'Z');
                assert(Number.isFinite(stamp.valueOf()) && stamp.toISOString().slice(0,19).replace('T',' ')===cell.value,'Invalid local timestamp');
            }
        }
        return JSON.stringify(row.map(c=>[c.kind,c.value]));
    });
    return [result.columns,ordered ? encoded : encoded.sort()];
}
// Matches actual source-native results with actual target execution results.
// Neither a parser rejection nor an expected rejection is a semantic pass.
// Independent reference for the six fixed rows in CrossDialectReplay.
// Compute peer groups directly, without using a database's rank or frame.
function checkNumericGroups(obs) {
    const sql=obs.input;
    const parsed=/\b(COUNT|MIN|MAX)\((\*|id|score)\) OVER \((?:PARTITION BY (grp|score) )?ORDER BY (.+?) GROUPS BETWEEN (.+?) AND (.+?)\) AS result_value/.exec(sql);
    assert(parsed,'Unreviewed GROUPS shape: '+obs.id);
    const [,op,arg,partition,order,start,end]=parsed;
    const rows=[10,null,10,-5,0,0].map((score,i)=>({score,id:i+1,grp:i<3?1:2}))
        .filter(r=>!sql.includes('WHERE id > 1') || r.id>1);
    const keys=order.split(', ').map(key=>{
        const parts=/^(id|grp|score)(?: (ASC|DESC))?(?: NULLS (FIRST|LAST))?$/.exec(key);
        assert(parts && (parts[1]!=='score' || parts[3]),'Unreviewed ordering: '+key);
        return parts;
    });
    const compareKeys=(a,b)=>{
        for(const [,field,direction,nulls] of keys){
            if(a[field]===b[field]) continue;
            if(a[field]===null || b[field]===null)
                return (a[field]===null)===(nulls==='FIRST')?-1:1;
            return (a[field]-b[field])*(direction==='DESC'?-1:1);
        }
        return 0;
    };
    const offset=bound=>{
        if(bound==='CURRENT ROW') return 0;
        const m=/^(UNBOUNDED|[0-9]+) (PRECEDING|FOLLOWING)$/.exec(bound);
        assert(m,'Unreviewed boundary: '+bound);
        return (m[1]==='UNBOUNDED'?Infinity:Number(m[1]))*(m[2]==='PRECEDING'?-1:1);
    };
    const expected=rows.map(row=>{
        const peers=[];
        for(const item of rows.filter(r=>!partition || r[partition]===row[partition]).sort(compareKeys)){
            if(!peers.length || compareKeys(peers.at(-1)[0],item)!==0) peers.push([]);
            peers.at(-1).push(item);
        }
        const current=peers.findIndex(group=>group.includes(row));
        const values=peers.filter((_,i)=>i>=current+offset(start) && i<=current+offset(end))
            .flat().map(r=>arg==='*'?1:r[arg]).filter(v=>v!==null);
        const value=op==='COUNT'?values.length:!values.length?null:
            op==='MIN'?Math.min(...values):Math.max(...values);
        return [row.id,value].map(n=>n===null?{kind:'null',value:null}:{kind:'number',value:String(n)});
    });
    assert.deepEqual(obs.result.rows.map(r=>[r[0],r.at(-1)]),expected,
        'GROUPS reference mismatch: '+obs.id+' '+obs.source+' -> '+obs.target);
}

export function compare(cases, observations) {
    assert(cases.length>0 && new Set(cases.map(c=>c.id)).size===cases.length);
    const sorted = new Map();
    const fixtureMap = new Map(cases.map(f=>[f.id,f]));
    const versions = {};
    const expected = new Set();
    const directions = new Map();
    for(const fixture of cases) {
        const pairs=fixtureDirections(fixture);
        directions.set(fixture.id,pairs);
        for(const {source,target} of pairs) {
            expected.add(key(source,source,fixture.id));
            expected.add(key(source,target,fixture.id));
        }
    }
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
            if(fixture.capability==='window.groups') checkNumericGroups(obs);
            canonical(obs.result,fixture.ordered,fixture.dateColumns,fixture.timestampColumns,fixture.booleanColumns);
            if(obs.kind==='compiled') assert(typeof obs.rendered==='string' && obs.rendered.length>0);
        }
        const k = key(obs.source,obs.target,obs.id);
        assert(expected.has(k),'Unexpected observation: '+k);
        assert(!sorted.has(k),'Duplicate observation: '+k);
        sorted.set(k,obs);
    }
    assert.equal(sorted.size,expected.size,'Incomplete native and translated observations');
    const results = [], native = [];
    const totals = {}, byDirection={};
    for (const source of providers) {
        for(const fixture of cases) {
            const targets=directions.get(fixture.id).filter(d=>d.source===source).map(d=>d.target);
            if(targets.length===0) continue;
            const control=sorted.get(key(source,source,fixture.id));
            assert(control, 'Missing native control');
            native.push(control);
            for (const target of providers) {
                if(!targets.includes(target)) continue;
                const obs=sorted.get(key(source,target,fixture.id));
                assert(obs,'Missing target observation');
                let status;
                if(control.outcome!=='Executed') status='SourceNativeError';
                else if(obs.outcome!=='Executed') status=obs.outcome;
                else status=JSON.stringify(canonical(control.result,fixture.ordered,fixture.dateColumns,fixture.timestampColumns,fixture.booleanColumns))===
                    JSON.stringify(canonical(obs.result,fixture.ordered,fixture.dateColumns,fixture.timestampColumns,fixture.booleanColumns)) ? 'Equivalent' : 'SemanticMismatch';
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
