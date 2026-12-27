import sys
sys.path.insert(0, __import__('os').path.dirname(__import__('os').path.abspath(__file__)))
from pathlib import Path as _P
HERE=_P(__file__).resolve().parent;REPO=HERE.parents[1]  # <repo>/tools/psyduck-yellow
from pathlib import Path
import sys,json,struct,ndspy.rom,ndspy.narc
from msgdecode import decode_messages
root=(REPO/'PKHeX.Core');out=HERE/'out';out.mkdir(exist_ok=True);rom=ndspy.rom.NintendoDSRom.fromFile(sys.argv[1])
text=ndspy.narc.NARC(rom.getFileByName('a/0/2/7'));mapping=json.loads((HERE/'text-map.json').read_text());chars={v:k for k,v in mapping.items()};chars.setdefault(0x1b3,"'")
def names(i):
 _,lines=decode_messages(text.files[i]);return [''.join(chars.get(v,'?' if v not in (0xffff,0xe000) else '') for v in row if v!=0xffff) for row in lines]
personal=ndspy.narc.NARC(rom.getFileByName('a/0/0/2')).files;items=ndspy.narc.NARC(rom.getFileByName('a/0/1/7')).files;addons=ndspy.narc.NARC(rom.getFileByName('a/0/2/8')).files
assert len(personal)>=1565 and all(len(v)==44 for v in personal);assert len(addons[7])>=len(personal)*2
species,moves,abilities,itemnames=[names(i) for i in [237,750,720,222]]
# rows 539 / 540 are Marowak (Cathy) and Cubone (Lisa): the game's own text calls them plain Marowak / Cubone, which would look like duplicates of the national ones in every list, so PKHeX labels them
for _row,(_was,_label) in {539:('Marowak','Marowak (Cathy)'),540:('Cubone','Cubone (Lisa)')}.items():
  if species[_row]==_was: species[_row]=_label
pockets=[[] for _ in range(8)]
for i,v in enumerate(items):
 if i and any(v):
  pocket=(struct.unpack_from('<H',v,8)[0]>>7)&15
  if pocket<8:pockets[pocket].append(i)
# Metadata is derived from released0038, never from retail national-index assumptions.
abilities12=[(struct.unpack_from('<H',v,22)[0],struct.unpack_from('<H',v,26)[0]) for v in personal];hidden=list(struct.unpack_from('<'+'H'*(len(addons[7])//2),addons[7]))[:len(personal)]
forms=list(struct.unpack_from('<'+'H'*(len(addons[11])//2),addons[11]));converted=bytearray()
for v in personal:
 b=bytearray(v);b[22]=v[22];b[23]=v[24];b[24]=v[26];b[25]=v[27];b[26:44]=bytes(18);converted+=b
res=root/'Resources/byte/personal/personal_psyduck_expanded';res.write_bytes(converted)
code='using System;\nnamespace PKHeX.Core;\npublic static partial class PsyduckYellowExpanded\n{\n'
for label,data in [('SpeciesNames',species),('MoveNames',moves),('AbilityNames',abilities),('ItemNames',itemnames)]:code+='    public static readonly string[] '+label+' = '+json.dumps(data,ensure_ascii=True).replace('\\u0000','')+';\n'
for label,data in [('Ability1',[v[0] for v in abilities12]),('Ability2',[v[1] or v[0] for v in abilities12]),('HiddenAbility',hidden),('FormMap',[v&0x7fff for v in forms])]:code+='    public static readonly ushort[] '+label+' = ['+','.join(map(str,data))+'];\n'
# met-location names the game renamed (text bank 279 vs the retail English HGSS list; apostrophe styles and the file's BOM are not differences)
_retail=(REPO/'PKHeX.Core/Resources/text/locations/gen4/text_hgss_00000_en.txt').read_text(encoding='utf-8').lstrip('\ufeff').splitlines();_norm=lambda t:t.replace('\u2019',"'")
_locs=[(i,n) for i,n in enumerate(names(279)) if i<len(_retail) and n and _norm(n)!=_norm(_retail[i])]
code+='    /// <summary>Met locations whose name the game changed (index, name), read from the ROM.</summary>\n    public static readonly (int Index, string Name)[] LocationNameOverrides = ['+', '.join('(%d, %s)'%(i,json.dumps(n,ensure_ascii=True)) for i,n in _locs)+'];\n'
code+='    public static readonly ushort[][] ItemPockets = [\n'+',\n'.join('        ['+','.join(map(str,vs))+']' for vs in pockets)+'\n    ];\n}\n'
(root/'Editing/PsyduckYellowExpanded.Resources.cs').write_text(code)
p=root/'Editing/PsyduckYellowExpanded.cs';p.write_text(p.read_text(encoding='utf-8-sig').replace('public static class PsyduckYellowExpanded','public static partial class PsyduckYellowExpanded'))
report={'species_records':len(personal),'moves':len(moves),'abilities':len(abilities),'items':len(itemnames),'pockets':[len(v) for v in pockets],'last_species':species[-1],'last_item':itemnames[-1],'form_table_entries':len(forms),'personal_resource_bytes':len(converted),'profile_source':'0044 novareon checkpoint'};(out/'resource-report.json').write_text(json.dumps(report,indent=2));print(json.dumps(report))
