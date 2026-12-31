const fs=require('fs'),assert=require('assert');
function gl(p){let b=fs.readFileSync(p);return JSON.parse(b.subarray(20,20+b.readUInt32LE(12)).toString())}
for(let k of ['Engine17','Volunteer','Rescue8']){
let a=gl(k+'/'+k+'.glb'),parts=JSON.parse(fs.readFileSync(k+'/Assembly.json'));assert.equal(a.meshes.length,parts.length)
for(let p of parts){let m=gl(k+'/Parts/'+p.name+'.glb');let v=a.nodes.find(o=>o.name===p.name);assert.equal(m.meshes.length,1);assert.equal(m.nodes[0].name,p.name);assert(p.xyz_gltf.every((x,i)=>Math.abs(x-(v.translation||[0,0,0])[i])<.0001));assert.equal(m.meshes[0].primitives.reduce((n,t)=>n+m.accessors[t.indices].count/3,0),p.triangles)}
console.log(k,parts.length,'OK')}
const {chromium}=require('C:/Users/trossu/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/playwright');(async()=>{let b=await chromium.launch({executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true}),p=await b.newPage({viewport:{width:1350,height:850}});await p.goto('file:///D:/breakToDawn/outputs/FireTrio/index.html');await p.locator('header').screenshot({path:'Overview.png'});for(let k of ['Engine17','Volunteer','Rescue8'])await p.locator('#'+k).screenshot({path:k+'/Sheet.png'});await b.close()})()

