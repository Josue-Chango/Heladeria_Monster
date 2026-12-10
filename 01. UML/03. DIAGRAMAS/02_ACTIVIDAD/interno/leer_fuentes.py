from pathlib import Path
from zipfile import ZipFile
import json
from lxml import etree

root=Path(__file__).resolve().parent
repo=Path(r'C:\Users\Usuario\Documents\GitHub\Heladeria_Monster\01. UML')
source=repo/'01. ERS'/'ERS_SIHM_GR02_CORREGIDO.docx'
ns={'w':'http://schemas.openxmlformats.org/wordprocessingml/2006/main'}
with ZipFile(source) as z:
    tree=etree.fromstring(z.read('word/document.xml'))
lines=[]
for node in tree.find('w:body',ns):
    kind=etree.QName(node).localname
    if kind=='p':
        text=''.join(node.xpath('.//w:t/text()',namespaces=ns))
        if text.strip():lines.append(text)
    elif kind=='tbl':
        for row in node.findall('w:tr',ns):
            cells=[' '.join(''.join(p.xpath('.//w:t/text()',namespaces=ns)) for p in c.findall('w:p',ns)) for c in row.findall('w:tc',ns)]
            lines.append(' | '.join(cells))
(root/'ers.json').write_text(json.dumps(lines,ensure_ascii=False,indent=2),encoding='utf-8')
ns={'a':'attribute','c':'collection','o':'object'}
previous=[]
files=[repo/'03. DIAGRAMAS'/'01_CASOS_USO'/'SIHM_GR02_ECUD_ACTUAL.oom']
files+=sorted((repo/'03. DIAGRAMAS'/'02_SECUENCIA'/'diagramas_individuales').glob('*.oom'))
for file in files:
    t=etree.parse(str(file))
    previous.append({'source':str(file),'model':t.xpath('string(//o:Model/a:Name)',namespaces=ns),'use_cases':t.xpath('//o:UseCase[@Id]/a:Name/text()',namespaces=ns),'messages':t.xpath('//o:Message[@Id]/a:Name/text()',namespaces=ns),'comments':t.xpath('//o:Model/a:Comment/text()',namespaces=ns)})
(root/'diagramas_anteriores.json').write_text(json.dumps(previous,ensure_ascii=False,indent=2),encoding='utf-8')
print(f'ERS: {len(lines)} párrafos y filas. Modelos anteriores leídos: {len(previous)}.')
for i,s in enumerate(lines):
    if 548<=i<=643 or 758<=i<=787:print(f'[{i}] {s}')
for model in previous[1:]:
    print('\n'+model['model'])
    for msg in model['messages']:print(msg.replace('\n',' '))
