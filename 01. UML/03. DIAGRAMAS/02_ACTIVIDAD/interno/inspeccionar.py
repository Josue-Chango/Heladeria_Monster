from lxml import etree as E
from pathlib import Path
ns={'o':'object','c':'collection','a':'attribute'}
p=E.parse('actividades_heladeria/diagramas_individuales/AD_CU_008_Cerrar_sesion.oom')
f=next(f for f in p.xpath('//o:ActivityFlow[@Id]',namespaces=ns) if f.findtext('a:Comment','',namespaces=ns).startswith('Informar que la sesión ya venció →'))
i=f.get('Id')
s=next(s for s in p.xpath('//o:FlowSymbol[@Id]',namespaces=ns) if s.find('c:Object/o:ActivityFlow',ns).get('Ref')==i)
print(E.tostring(s,encoding='unicode'))
for k in ['SourceSymbol','DestinationSymbol']:
    i=s.find('c:'+k,ns)[0].get('Ref')
    print(k,E.tostring(p.xpath('//*[@Id=$id]',id=i)[0],encoding='unicode')[:1500])
print(E.tostring(f,encoding='unicode'))
