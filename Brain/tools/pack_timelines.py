"""Packs cactbot's timelines (Apache-2.0) into Core\\Timelines.bin for BossMemory.cs: python pack_timelines.py <cactbot repo>
"PBTL" int count, count x (uint territory, int offset, int length), then one deflated text block per duty."""
import os, struct, sys, zlib
import timelines

lib = timelines.load(sys.argv[1], True)
blocks, index, at = [], [], 0
marked = 0
for zone, (name, es, kind, mk) in sorted(lib.items()):
    lines = []
    # a cast and its hit often have two ids under one name: the mark belongs to the name
    byname = {e.name: mk[i] for e in es for i in e.ids if i in mk}
    marked += len(byname)
    for e in es:
        keep = e.ids and e.kind in ('Ability', 'StartsUsing')
        if not keep and not (e.force and e.jump):
            continue
        lines.append('\t'.join([f'{e.t:g}', 'S' if e.kind == 'StartsUsing' else 'A', '1' if keep and e.sync else '0', f'{e.before:g}', f'{e.after:g}',
                                '-' if e.jump is None else f'{e.jump:g}', '1' if e.force else '0', ','.join(str(i) for i in sorted(e.ids)) if keep else '', byname.get(e.name, '-') if keep else '-']))
    if not lines:
        continue
    c = zlib.compressobj(9, zlib.DEFLATED, -15)
    b = c.compress('\n'.join(lines).encode('ascii')) + c.flush()
    index.append((zone, at, len(b))); blocks.append(b); at += len(b)
out = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Core', 'Timelines.bin')
with open(out, 'wb') as f:
    f.write(b'PBTL' + struct.pack('<i', len(index)))
    for z, o, n in index: f.write(struct.pack('<Iii', z, o, n))
    for b in blocks: f.write(b)
print(len(index), 'duties,', marked, 'attacks marked as raidwide or tankbuster,', os.path.getsize(out) // 1024, 'KB; biggest block', max(n for _, _, n in index), 'bytes')
