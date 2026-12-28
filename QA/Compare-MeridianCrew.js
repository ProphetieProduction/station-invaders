// node QA/Compare-MeridianCrew.js <Route-folder> <Route-folder> [...]
// Same trial APK, Test-MeridianRoute.ps1 -Solo -ReleaseLift -ProfileCrew Auto or Full.
"use strict";
const fs = require("node:fs"), path = require("node:path"), assert = require("node:assert/strict");
// A single -CompareHull folder instead compares interleaved blocks with Auto crew.
const dirs = process.argv.slice(2);
const hull = dirs.length === 1;
const runs = dirs.flatMap(dir => {
    const read = file => fs.readFileSync(path.join(dir, file), "utf8").trim().replaceAll("\r", "");
    const [flag, ...instructions] = read("MeridianTraversal.txt").split("\n");
    const log = read("Run.log");
    assert(log.includes("[Meridian] " + flag), "Missing crew mode in " + dir);
    const events = log.match(/\[Orbit QA\].*/g);
    const finish = log.match(/PASS witnessed and answered n=(\d+)/);
    assert(finish && !/FATAL EXCEPTION|Exception:|Shader error|\[Orbit QA\] FAIL/.test(log), "Incomplete replay in " + dir);
    const [header, ...lines] = read("CrewFrames.csv").split("\n");
    assert.equal(header, "mode,tick,frame,update,late,crew,visibility,gc,cpu,main,wait,render,gpu");
    const keys = header.split(",").slice(1);
    const frames = lines.map(line => {
        const [mode, ...values] = line.split(",");
        if (hull) assert.equal(mode, [0,3].includes(Math.floor(+values[0]/60)%4) ? "HullOn" : "HullOff");
        else assert.equal(flag, "profile-" + mode.toLowerCase());
        assert(values.length === keys.length && values.every(x => x && Number.isFinite(+x)));
        return Object.fromEntries(keys.map((key,i) => [key, +values[i]]));
    });
    const entry = +log.match(/room=Halden n=(\d+)/)[1];
    const lift = log.match(/crew budget room=Halden-lift full=(\d+) drawn=(\d+) saved=(\d+)/);
    assert.equal(+lift[1] - +lift[2], +lift[3]);
    if (hull) assert.equal(flag, "profile-hull");
    assert(hull || flag === "profile-auto" ? +lift[3] >= 30000 : flag === "profile-full" && +lift[3] === 0);
    const eyes = [...new Set(Array.from(log.matchAll(/ fps, .*XR True stereo=True eye=(\d+x\d+)/g), m => m[1]))];
    assert.equal(eyes.length, 1);
    const rows = frames.filter(r => r.tick >= entry);
    assert.equal(rows.length, +finish[1] - entry);
    assert(rows.every((r,i) => r.tick === entry + i && r.frame > 0), "Missing or duplicate Halden ticks");
    const run = {name:path.basename(dir), flag, saved:+lift[3], rows, match:{instructions,events,eyes,entry}};
    if (!hull) return run;
    const omitted = log.match(/hull room=Halden-lift omitted=(\d+)/);
    assert(omitted && +omitted[1] > 0, "No active hull filtering at the lift");
    // Only complete on/off/off/on cycles. Drop six frames per block for pipeline latency.
    const first = Math.ceil(entry/240)*240, end = Math.floor(+finish[1]/240)*240;
    assert(end > first);
    const steady = rows.filter(r => r.tick >= first && r.tick < end && r.tick%60 >= 6);
    return ["HullOn","HullOff"].map((flag,i) => ({...run,flag,saved:i?0:+omitted[1],
        rows:steady.filter(r => [0,3].includes(Math.floor(r.tick/60)%4) === (i===0))}));
});
assert(new Set(runs.map(r => r.flag)).size === 2, "Supply both Auto and Full runs");
for (const run of runs) for (const key of Object.keys(run.match)) {
    assert(JSON.stringify(run.match[key]) === JSON.stringify(runs[0].match[key]), key + " changed in " + run.name);
}
const round = x => +x.toFixed(3);
const mean = xs => xs.reduce((sum,x) => sum+x,0) / xs.length;
const percentile = (xs,p) => xs.slice().sort((a,b) => a-b)[Math.ceil(xs.length*p)-1];
console.log(hull?"Interleaved Halden ticks per mode":"Matched Halden ticks",runs[0].rows.length,"at",runs[0].match.eyes[0],"per eye. Times in ms.");
console.table(runs.map(({name,flag,saved,rows}) => {
    const times = rows.map(r => r.frame);
    return {name,flag,saved,fps:round(1000/mean(times)),p50:round(percentile(times,.5)),p95:round(percentile(times,.95)),
        p99:round(percentile(times,.99)),max:round(Math.max(...times)),over33:times.filter(t => t > 100/3).length,
        over33WithLogicUnder10:rows.filter(r => r.frame > 100/3 && r.update+r.late < 10).length,
        over33WithGC:rows.filter(r => r.frame > 100/3 && r.gc > 0).length,
        gc:rows.filter(r => r.gc > 0).length};
}));
if (!hull) {
    const repeated = runs[0].rows.filter((_,i) => runs.every(run => run.rows[i].frame > 100/3));
    console.log("Ticks over 33.33 ms in every pass:", repeated.length, repeated.slice(0,10).map(r => r.tick));
}
console.log("Mean / p99 / maximum. Crew selection and visibility are included in LateUpdate.");
console.log("Unity thread and GPU timings are delayed. Unavailable counters are blank.");
console.table(runs.map(({name,rows}) => {
    const result = {name};
    for(const key of ["update","late","crew","visibility","cpu","main","wait","render","gpu"]){
        const xs = rows.filter(r => !["cpu","main","wait","render","gpu"].includes(key) || r.cpu > 0).map(r => r[key]);
        result[key] = xs.some(x => x > 0) ? [mean(xs),percentile(xs,.99),Math.max(...xs)].map(round).join("/") : "";
    }
    return result;
}));
