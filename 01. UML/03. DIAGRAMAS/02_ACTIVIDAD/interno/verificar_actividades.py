import json,re,sys
from pathlib import Path
from collections import Counter,defaultdict
from lxml import etree as E
from PIL import Image
sys.stdout.reconfigure(encoding='utf-8')
base=Path('actividades_heladeria')
ns={'o':'object','c':'collection','a':'attribute'}
manifest=json.loads((base/'interno/manifest.json').read_text('utf-8'))
reports=[]
for m in manifest:
    p=base/'diagramas_individuales'/f"{m['file']}.oom"
    t=E.parse(str(p))
    ids={e.get('Id'):e for e in t.xpath('//*[@Id]')}
    assert len(ids)==len(t.xpath('//*[@Id]')),(p,'IDs repetidos')
    for e in t.xpath('//*[@Ref]'):assert e.get('Ref') in ids,(p,'referencia rota',e.get('Ref'))
    for kind,count in [('ActivityDiagram',1),('OrganizationUnit',2),('SwimlaneGroupSymbol',1),('SwimlaneSymbol',2),('ActivityFlow',m['flows'])]:
        assert len(t.xpath('//o:'+kind+'[@Id]',namespaces=ns))==count,(p,kind)
    assert not t.xpath('//o:UseCaseDiagram[@Id]|//o:SequenceDiagram[@Id]',namespaces=ns)
    node_types=['Activity','Decision','Start','End']
    nodes={k:e for k,e in ids.items() if E.QName(e).localname in node_types}
    assert len(nodes)==m['nodes'],(p,'nodos')
    edges=[];ins=Counter();outs=Counter();guards=defaultdict(list)
    flows=t.xpath('//o:ActivityFlow[@Id]',namespaces=ns)
    for f in flows:
        to=f.find('c:Object1',ns)[0].get('Ref');fr=f.find('c:Object2',ns)[0].get('Ref')
        assert fr in nodes and to in nodes
        edges.append((fr,to));ins[to]+=1;outs[fr]+=1
        guards[fr].append(f.findtext('a:ConditionAlias','',ns))
        syms=[s for s in t.xpath('//o:FlowSymbol[@Id]',namespaces=ns) if s.find('c:Object/o:ActivityFlow',ns).get('Ref')==f.get('Id')]
        assert len(syms)==1
        s=syms[0]
        for end,nid in [('SourceSymbol',fr),('DestinationSymbol',to)]:
            sid=s.find('c:'+end,ns)[0].get('Ref')
            assert ids[sid].find('c:Object',ns)[0].get('Ref')==nid,(p,'orientación de flujo')
        assert len(re.findall(r'\(-?\d+,-?\d+\)',s.findtext('a:ListOfPoints','',ns)))>=2
    starts=[];ends=[]
    for k,n in nodes.items():
        kind=E.QName(n).localname
        if kind=='Activity':assert ins[k]==1 and outs[k]==1,(p,'acción con unión implícita',k)
        elif kind=='Start':assert ins[k]==0 and outs[k]==1;starts.append(k)
        elif kind=='End':
            assert ins[k]>=1 and outs[k]==0
            assert n.findtext('a:ActivityTermination','',ns)=='1'
            ends.append(k)
        elif outs[k]>1:
            assert ins[k]==1 and all(guards[k]) and len(set(guards[k]))==outs[k],(p,'decisión sin guardas')
        else:assert ins[k]>=2 and outs[k]==1,(p,'unión incorrecta',k)
        unit=next((c[0] for c in n if E.QName(c).localname.endswith('OrganizationUnit')),None)
        assert unit is not None
        syms=[s for s in t.xpath('//c:SubSymbols/*[@Id]',namespaces=ns) if s.find('c:Object',ns) is not None and s.find('c:Object',ns)[0].get('Ref')==k]
        assert len(syms)==1,(p,'símbolo de nodo')
        lane=syms[0].getparent().getparent()
        assert E.QName(lane).localname=='SwimlaneSymbol'
        assert lane.find('c:Object/o:OrganizationUnit',ns).get('Ref')==unit.get('Ref')
    def reach(initial,reverse=False):
        seen=set(initial);todo=list(initial)
        while todo:
            k=todo.pop()
            for a,b in edges:
                if reverse:a,b=b,a
                if a==k and b not in seen:seen.add(b);todo.append(b)
        return seen
    assert len(starts)==1 and reach(starts)==set(nodes) and reach(ends,True)==set(nodes)
    png=p.with_suffix('.png')
    im=Image.open(png);im.verify()
    assert png.stat().st_size>80000,(p,'exportación incompleta')
    reports.append({**m,'status':'OK','png_bytes':png.stat().st_size})
(base/'interno/verificacion.json').write_text(json.dumps(reports,ensure_ascii=False,indent=2),'utf-8')
print(json.dumps([{'cu':r['cu'],'nodos':r['nodes'],'flujos':r['flows'],'resultado':r['status']} for r in reports],ensure_ascii=False,indent=2))
