from pathlib import Path
import json, hashlib
root=Path(__file__).resolve().parent
out=root.parents[1]/'Assets/Expedition/Content'
def compile_book(book):
    for k in ('maps','cards','towerRules'):
        book[k].sort(key=lambda row:row['id'])
    payload=json.dumps(book,ensure_ascii=False,separators=(',',':'),sort_keys=True,allow_nan=False)
    return {'ExpeditionBook.json':payload,'ExpeditionManifest.json':json.dumps(dict(schemaVersion=1,contentVersion=book['version'],rulesVersion='1.3',rngVersion=1,file='ExpeditionBook.json',sha256=hashlib.sha256(payload.encode()).hexdigest()),indent=2)}
def render_traditional(phrases):
    entries=sorted(phrases.items())
    quote=lambda text:json.dumps(text,ensure_ascii=False)
    lines=['// Generated from Luban/Expedition/Traditional.json. Keep translations in the source file.',
        'using System.Collections.Generic;', 'namespace Songfeng','{','internal static class TraditionalText','{',
        '    static readonly Dictionary<string,string> Text=new Dictionary<string,string>('+str(len(entries))+');',
        '    public static bool TryRead(string key,out string text)=>Text.TryGetValue(key,out text);',
        '    static TraditionalText()', '    {']
    for i in range(0,len(entries),80):
        lines.append('        Fill'+str(i//80)+'();')
    lines.append('    }')
    for i in range(0,len(entries),80):
        lines+=['    static void Fill'+str(i//80)+'()', '    {']
        for source,value in entries[i:i+80]:
            lines.append('        Text.Add('+quote(source)+','+quote(value)+');')
        lines.append('    }')
    return '\n'.join(lines+['}','}',''])

if __name__=='__main__':
    files=compile_book(json.loads((root/'Book.json').read_text(encoding='utf-8-sig')))
    phrases=json.loads((root/'Traditional.json').read_text(encoding='utf-8-sig'))
    files['../Client/TraditionalText.cs']=render_traditional(phrases)
    for name,body in files.items():
        target=out/name
        if not target.exists() or target.read_bytes()!=body.encode():
            target.write_bytes(body.encode())
