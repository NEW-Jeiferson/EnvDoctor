import fs from 'node:fs';
const dir='/evidence';
const base='http://api:8080';
const steps=[];
async function request(method,path,body,expected) {
  const start=Date.now();
  const res=await fetch(base+path,{method,headers:body?{'Content-Type':'application/json'}:{},body:body?JSON.stringify(body):undefined,signal:AbortSignal.timeout(320000)});
  const text=await res.text();
  steps.push({method,path,status:res.status,seconds:(Date.now()-start)/1000});
  fs.writeFileSync(`${dir}/docker-resultados${process.argv[2]==='error'?'-error':''}.json`,JSON.stringify(steps,null,2));
  console.log(`${method} ${path} => ${res.status} (${steps.at(-1).seconds}s)`);
  if(res.status!==expected) throw Error(`Expected ${expected}: ${text}`);
  return text?JSON.parse(text):null;
}
if(process.argv[2]==='error') {
  const ctx=JSON.parse(fs.readFileSync(`${dir}/docker-contexto.json`));
  const consent=`/api/projects/${ctx.projectId}/consent`;
  await request('PUT',consent,null,200);
  await request('POST',`/api/scans/${ctx.scanId}/assistant`,{question:ctx.question},502);
  await request('DELETE',consent,null,200);
} else {
  try { await fetch('http://1.1.1.1',{signal:AbortSignal.timeout(3000)}); throw Error('Unexpected internet access'); }
  catch(e) { if(e.message==='Unexpected internet access') throw e; console.log(`Sin salida a internet: ${e.cause?.code??e.name}`); }
  const web=await fetch('http://web',{signal:AbortSignal.timeout(10000)});
  if(web.status!==200) throw Error(`Web: ${web.status}`);
  console.log('Web HTTP 200 en red aislada');
  const health=await fetch(base+'/health',{signal:AbortSignal.timeout(10000)});
  if(health.status!==200) throw Error(`Health: ${health.status}`);
  const report=JSON.parse(fs.readFileSync(`${dir}/informe-cli.json`));
  report.projectName=`RFC009-Docker-${Date.now()}`;
  const question='Que problemas de dependencias tiene este proyecto y como los resuelvo? Cita los hallazgos.';
  const created=await request('POST','/api/scans',report,201);
  await request('GET',`/api/scans/${created.id}`,null,200);
  const projects=await request('GET','/api/projects',null,200);
  const project=projects.find(p=>p.name===report.projectName);
  if(!project) throw Error('Project missing');
  const ask=`/api/scans/${created.id}/assistant`;
  const consent=`/api/projects/${project.id}/consent`;
  fs.writeFileSync(`${dir}/docker-contexto.json`,JSON.stringify({projectId:project.id,scanId:created.id,question},null,2));
  await request('POST',ask,{question},403);
  const grant=await request('PUT',consent,null,200);
  if(grant.provider!=='ollama') throw Error('Wrong provider');
  const answer=await request('POST',ask,{question},200);
  fs.writeFileSync(`${dir}/docker-respuesta-asistente.json`,JSON.stringify(answer,null,2));
  if(!answer.answer?.trim()||!answer.citations?.length) throw Error('Missing answer or citations');
  for(const citation of answer.citations) {
    if(!report.findings.some(f=>f.id===citation.findingId&&(!citation.file||f.file===citation.file))) throw Error('Invalid citation');
  }
  await request('DELETE',consent,null,200);
  await request('POST',ask,{question},403);
  console.log(`PASS: ${answer.citations.length} citas validas; descartadas=${answer.discardedCitations}`);
}
