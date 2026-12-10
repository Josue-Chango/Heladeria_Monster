import fs from 'node:fs';
import path from 'node:path';
import {randomUUID} from 'node:crypto';
import {flows} from './flujos.mjs';

const base=path.resolve('actividades_heladeria');
const out=path.join(base,'diagramas_individuales');
fs.mkdirSync(out,{recursive:true});
const xml=s=>String(s??'').replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;').replaceAll('"','&quot;');
const at=(k,v)=>`<a:${k}>${xml(v)}</a:${k}>`;
const col=(k,v)=>`<c:${k}>${v}</c:${k}>`;
const obj=(k,id,v)=>`<o:${k} Id="${id}">${v}</o:${k}>`;
const ref=(k,id)=>`<o:${k} Ref="${id}"/>`;
const guid=()=>randomUUID().toUpperCase();
const wrap=(text,len)=>{let lines=[],line='';for(const word of text.split(/\s+/)){if(line&&line.length+word.length+1>len){lines.push(line);line='';}line+=(line?' ':'')+word;}if(line)lines.push(line);return lines.join('\n');};
const template=fs.readFileSync('C:/Program Files/SAP/PowerDesigner 16/ShellNew/pdmodel16.oom','utf8');
const sample=fs.readFileSync('C:/Program Files/SAP/PowerDesigner 16/Examples/UML2 Sample.oom','utf8');
const language=template.match(/<c:ObjectLanguage>[\s\S]*?<\/c:ObjectLanguage>/)[0];
const target=col('TargetModels',template.match(/<o:TargetModel Id="o6">[\s\S]*?<\/o:TargetModel>/)[0]);
let prefs=sample.match(/<o:ActivityDiagram Id="[^"]+">[\s\S]*?<a:DisplayPreferences>([\s\S]*?)<\/a:DisplayPreferences>/)[1];
prefs=prefs.replace('Show Swimlane=No','Show Swimlane=Yes').replace('Show Page Delimiter=Yes','Show Page Delimiter=No').replace('Activate automatic link routing=Yes','Activate automatic link routing=No');
const scale=0.7;
const rowPitch=14000;
const p=v=>Math.round(v*scale);
const rect=([x1,y1,x2,y2])=>`((${p(x1)},${p(-y2)}), (${p(x2)},${p(-y1)}))`;
const point=([x,y])=>`(${p(x)},${p(-y)})`;
const manifest=[];

for(const f of flows){
 let counter=10;const id=()=>`o${counter++}`;
 const modelGuid=guid(),diagramId=id(),units={cliente:id(),sistema:id()},laneIds={cliente:id(),sistema:id()};
 const maxRow=Math.max(...f.nodes.map(n=>n.row)),bottom=25000+maxRow*rowPitch+9000;
 const nodes=new Map();
 for(const n of f.nodes){
   const x=n.lane==='cliente'?34000:n.slot==='alt'?136000:95000;
   const y=25000+n.row*rowPitch;
   let [w,h]=n.type==='action'?[30000,7000]:n.type==='decision'?[23000,10500]:n.type==='merge'?[3300,3300]:[2400,2400];
   nodes.set(n.id,{...n,oid:id(),sid:id(),x,y,w,h,box:[x-w/2,y-h/2,x+w/2,y+h/2],klass:{action:'Activity',decision:'Decision',merge:'Decision',start:'Start',end:'End'}[n.type],symbol:{action:'ActivitySymbol',decision:'BaseDecisionSymbol',merge:'BaseDecisionSymbol',start:'StartSymbol',end:'EndSymbol'}[n.type]});
 }
 const degree=new Map([...nodes.keys()].map(k=>[k,{in:0,out:0}]));
 for(const e of f.edges){if(!nodes.has(e.from)||!nodes.has(e.to))throw Error(`${f.id}: missing endpoint`);degree.get(e.from).out++;degree.get(e.to).in++;}
 for(const n of nodes.values()){const q=degree.get(n.id);if(n.type==='action'&&(q.in!==1||q.out!==1)||n.type==='decision'&&(q.in!==1||q.out<2)||n.type==='merge'&&(q.in<2||q.out!==1)||n.type==='start'&&(q.in||q.out!==1)||n.type==='end'&&(!q.in||q.out))throw Error(`${f.id}: degree ${n.id} ${JSON.stringify(q)}`);}
 const reach=(starts,reverse=false)=>{const seen=new Set(starts),todo=[...starts];while(todo.length){const k=todo.pop();for(const e of f.edges){const from=reverse?e.to:e.from,to=reverse?e.from:e.to;if(from===k&&!seen.has(to)){seen.add(to);todo.push(to);}}}return seen;};
 if(reach(f.nodes.filter(n=>n.type==='start').map(n=>n.id)).size!==nodes.size||reach(f.nodes.filter(n=>n.type==='end').map(n=>n.id),true).size!==nodes.size)throw Error(`${f.id}: disconnected graph`);
 for(const n of f.nodes.filter(n=>n.type==='decision')){const es=f.edges.filter(e=>e.from===n.id);if(es.some(e=>!e.condition)||new Set(es.map(e=>e.condition)).size!==es.length)throw Error(`${f.id}: guards ${n.id}`);}
 const elements={Activities:[],Starts:[],Ends:[],Decisions:[],Flows:[]};
 const laneSymbols={cliente:[],sistema:[]};
 for(const n of nodes.values()){
   let text=n.type==='action'?wrap(n.display||n.text,26):n.type==='decision'?wrap(n.display||n.text,16):'';
   let content=at('ObjectID',guid())+at('Name',text)+at('Code',`CU${f.id}_${n.id}`)+at('Comment',n.text||{merge:'Unión de rutas alternativas (sin sincronización).',start:'Inicio de la actividad.',end:'Fin de la actividad.'}[n.type]);
   if(n.type==='action')content+=at('ActionType','UNDEF');
   if(n.type==='end')content+=at('ActivityTermination',1);
   content+=col('OrganizationUnit',ref('OrganizationUnit',units[n.lane]));
   elements[{Activity:'Activities',Start:'Starts',End:'Ends',Decision:'Decisions'}[n.klass]].push(obj(n.klass,n.oid,content));
   const fill=['start','end'].includes(n.type)?0:n.type==='action'?(n.lane==='cliente'?16777215:16775405):16777215;
   let symbol=at('IconMode',-1)+at('Rect',rect(n.box))+at('AutoAdjustToText',0)+at('ManuallyResized',1)+at('LineColor',0)+at('LineWidth',2)+at('FillColor',fill)+at('BrushStyle',0)+at('ShadowColor',16777215)+at('FontList','STRN 0 Arial,12,N\nDISPNAME 0 Arial,12,N\nLABL 0 Arial,12,N\nDEXN 0 Arial,11,N\nDEXP 0 Arial,11,N')+col('Object',ref(n.klass,n.oid));
   laneSymbols[n.lane].push(obj(n.symbol,n.sid,symbol));
 }
 const flowSymbols=[];
 const top=n=>[n.x,n.y-n.h/2],bottomPort=n=>[n.x,n.y+n.h/2],right=n=>[n.x+n.w/2,n.y],left=n=>[n.x-n.w/2,n.y];
 let back=0;
 for(const e of f.edges){
   const from=nodes.get(e.from),to=nodes.get(e.to),eid=id(),sid=id();
   let pts,route=e.route;
   if(route==='auto'&&to.y<from.y)route='return';
   if(route==='auto'&&to.y===from.y){
     pts=from.x>to.x?[left(from),right(to)]:[right(from),left(to)];
   }else if(route==='right'){
     const b=left(to),a=right(from);pts=a[1]===b[1]?[a,b]:[a,[b[0]-4500,a[1]],[b[0]-4500,b[1]],b];
   }else if(route==='outer'){
     const a=right(from),b=top(to),track=159000;pts=[a,[track,a[1]],[track,b[1]-2500],[b[0],b[1]-2500],b];
   }else if(route==='middle'){
     const a=bottomPort(from),b=top(to),track=117000;pts=[a,[a[0],a[1]+1500],[track,a[1]+1500],[track,b[1]-2500],[b[0],b[1]-2500],b];
   }else if(route==='return'||route==='return_system'){
     const a=left(from),b=top(to),track=route==='return_system'?69000:10000+(back++%3)*2500;pts=[a,[track,a[1]],[track,b[1]-2500],[b[0],b[1]-2500],b];
   }else if(route==='left'){
     const a=from.lane==='cliente'?right(from):left(from),b=top(to),track=73000;pts=[a,[track,a[1]],[track,b[1]-2500],[b[0],b[1]-2500],b];
   }else{
     const a=bottomPort(from),b=top(to);pts=a[0]===b[0]?[a,b]:[a,[a[0],b[1]-2500],[b[0],b[1]-2500],b];
   }
   pts=pts.filter((q,i)=>!i||q[0]!==pts[i-1][0]||q[1]!==pts[i-1][1]);
   const comment=`${from.text||from.type} → ${to.text||to.type}${e.condition?' ['+e.condition+']':''}`;
   elements.Flows.push(obj('ActivityFlow',eid,at('ObjectID',guid())+at('Code',`CU${f.id}_${e.from}_${e.to}`)+at('Comment',comment)+(e.condition?at('ConditionAlias',e.condition):'')+col('Object1',ref(to.klass,to.oid))+col('Object2',ref(from.klass,from.oid))));
   const xs=pts.map(q=>q[0]),ys=pts.map(q=>q[1]);
   flowSymbols.push(obj('FlowSymbol',sid,at('Rect',rect([Math.min(...xs)-500,Math.min(...ys)-500,Math.max(...xs)+500,Math.max(...ys)+500]))+at('ListOfPoints','('+pts.map(point).join(',')+')')+(e.condition&&pts[0][0]===pts[1][0]?at('SourceTextOffset','(1400, 0)'):'')+at('CornerStyle',2)+at('ArrowStyle',1)+at('LineColor',0)+at('LineWidth',2)+at('FontList','SOURCE 0 Arial,12,N\nDESTINATION 0 Arial,12,N')+col('SourceSymbol',ref(from.symbol,from.sid))+col('DestinationSymbol',ref(to.symbol,to.sid))+col('Object',ref('ActivityFlow',eid))));
 }
 const free=(type,box,text='',font='Arial,18,B',fill=16777215,line=16777215)=>obj(type,id(),at('Rect',rect(box))+at('Text',text)+at('TextStyle',4113)+at('AutoAdjustToText',0)+at('ManuallyResized',1)+at('LineColor',line)+at('FillColor',fill)+at('FontName',font));
 const header=free('TextSymbol',[5000,1200,165000,6500],`CU-${f.id} · ${f.name}`,'Arial,24,B')+free('TextSymbol',[5000,6800,165000,11000],f.pre,'Arial,14,N');
 const lanes=['cliente','sistema'].map(lane=>obj('SwimlaneSymbol',laneIds[lane],at('IconMode',-1)+at('Rect',rect([lane==='cliente'?5000:65000,12000,lane==='cliente'?65000:165000,bottom]))+at('AutoAdjustToText',0)+at('LineColor',0)+at('LineWidth',2)+at('FillColor',16777215)+at('BrushStyle',0)+at('FontList','STRN 0 Arial,16,B\nDISPNAME 0 Arial,18,B')+col('SubSymbols',laneSymbols[lane].join(''))+col('Object',ref('OrganizationUnit',units[lane])))).join('');
 const footer=free('TextSymbol',[5000,bottom+1500,165000,bottom+9500],wrap(f.note,158),'Arial,13,N')+free('TextSymbol',[5000,bottom+10000,165000,bottom+17000],`Trazabilidad: ${f.req}\nERS corregido · Casos de uso y secuencias SIHM GR02.\nCírculo negro: inicio. Diana: fin. Rombo: decisión o unión alternativa. [Sí]/[No]: condiciones.`,'Arial,12,N');
 const laneGroup=obj('SwimlaneGroupSymbol',id(),at('Rect',rect([5000,12000,165000,bottom]))+at('LineColor',0)+col('SubSymbols',lanes));
 const symbols=header+laneGroup+flowSymbols.join('')+footer;
 const organization=col('OrganizationUnits',['cliente','sistema'].map(lane=>obj('OrganizationUnit',units[lane],at('ObjectID',guid())+at('Name',lane==='cliente'?'Cliente':'Sistema (navegador y servidor)')+at('Code',lane.toUpperCase()))).join(''));
 const diagram=obj('ActivityDiagram',diagramId,at('ObjectID',guid())+at('Name',`CU-${f.id} — ${f.name}`)+at('Code',f.file)+at('Comment',`${f.pre}\n${f.note}\nTrazabilidad: ${f.req}`)+`<a:DisplayPreferences>${prefs}</a:DisplayPreferences>`+at('SwimlaneHeaderHeight',p(6000))+col('Symbols',symbols));
 const model=at('ObjectID',modelGuid)+at('Name',`SIHM · Actividad CU-${f.id} · ${f.name}`)+at('Code',f.file)+at('Comment',`Diagrama de actividades individual basado en ERS_SIHM_GR02_CORREGIDO.docx y modelos CU/SD CU-${f.id}.\n${f.pre}\n${f.note}\n${f.req}`)+language+col('DefaultDiagram',ref('ActivityDiagram',diagramId))+col('ActivityDiagrams',diagram)+organization+Object.entries(elements).map(([k,v])=>col(k,v.join(''))).join('')+target;
 const data=`<?xml version="1.0" encoding="UTF-8"?>\n<?PowerDesigner AppLocale="UTF16" ID="{${modelGuid}}" Name="${f.file}" Objects="${counter}" Symbols="${f.nodes.length+f.edges.length+8}" Target="Java" TargetLink="Reference" Type="{18112060-1A4B-11D1-83D9-444553540000}" signature="CLD_OBJECT_MODEL" version="16.6.1.5066"?>\n<Model xmlns:a="attribute" xmlns:c="collection" xmlns:o="object">${obj('RootObject','o1',col('Children',obj('Model','o2',model)))}</Model>\n`;
 fs.writeFileSync(path.join(out,f.file+'.oom'),data,'utf8');
 manifest.push({cu:`CU-${f.id}`,name:f.name,file:f.file,nodes:nodes.size,flows:f.edges.length,decisions:f.nodes.filter(n=>n.type==='decision').length,trace:f.req});
}
fs.writeFileSync(path.join(base,'interno','manifest.json'),JSON.stringify(manifest,null,2));
const vbs=`Option Explicit\r\nDim model, diagram, folder, filename, files\r\nfolder = "${out}\\"\r\nfiles = Array(${flows.map(f=>'"'+f.file+'.oom"').join(', ')})\r\nFor Each filename In files\r\n  Set model = OpenModel(folder & filename)\r\n  If model Is Nothing Then Err.Raise 1001, , "No se pudo abrir " & filename\r\n  If model.ActivityDiagrams.Count <> 1 Then Err.Raise 1002, , "Se esperaba una actividad individual"\r\n  Set diagram = model.ActivityDiagrams.Item(0)\r\n  diagram.OpenView\r\n  diagram.ExportImage folder & Left(filename, Len(filename)-4) & ".png"\r\n  model.Save folder & filename\r\n  Output "Actividad guardada: " & filename\r\n  model.Close False\r\nNext\r\nOutput "LISTO: 8 actividades individuales exportadas y guardadas."\r\n`;
fs.writeFileSync(path.join(base,'interno','exportar_actividades.vbs'),'\uFEFF'+vbs,'utf8');
console.log(JSON.stringify(manifest,null,2));
