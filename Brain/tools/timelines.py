"""Reads cactbot's boss timelines (Apache-2.0, https://github.com/OverlayPlugin/cactbot) for score.py.
load(repo) -> {territory id: [Entry]}, one timeline file per duty; all bosses of a dungeon share one clock."""
import os, re

LINE = re.compile(r'^(\d+(?:\.\d+)?)\s+"([^"]*)"\s*(#?)\s*(\w+)?\s*(\{.*?\})?\s*(.*)$')
IDS = re.compile(r'id:\s*(\[[^\]]*\]|"[^"]*")')


class Entry:
    __slots__ = ('t', 'name', 'kind', 'ids', 'sync', 'before', 'after', 'jump', 'force')

    def __init__(self, t, name, kind, ids, sync, before, after, jump, force):
        self.t, self.name, self.kind, self.ids, self.sync = t, name, kind, ids, sync
        self.before, self.after, self.jump, self.force = before, after, jump, force


def expand(pat):
    """'6(29A|31[BCD])' -> {0x629A, 0x631B, ...}; small regexes only."""
    out = ['']
    i = 0
    while i < len(pat):
        c = pat[i]
        if c == '(':
            depth, j = 1, i + 1
            while depth:
                depth += {'(': 1, ')': -1}.get(pat[j], 0)
                j += 1
            body = pat[i + 1:j - 1]
            if body.startswith('?:'):
                body = body[2:]
            alts, d, cur = [], 0, ''
            for ch in body:
                if ch == '|' and d == 0:
                    alts.append(cur); cur = ''
                    continue
                d += {'(': 1, ')': -1}.get(ch, 0)
                cur += ch
            alts.append(cur)
            opts = [o for a in alts for o in expand_s(a)]
            i = j
        elif c == '[':
            j = pat.index(']', i)
            opts, k, body = [], 0, pat[i + 1:j]
            while k < len(body):
                if k + 2 < len(body) and body[k + 1] == '-':
                    opts += [chr(x) for x in range(ord(body[k]), ord(body[k + 2]) + 1)]
                    k += 3
                else:
                    opts.append(body[k]); k += 1
            i = j + 1
        else:
            opts, i = [c], i + 1
        out = [a + b for a in out for b in opts]
        if len(out) > 400:
            return []
    return out


def expand_s(pat):
    return [''] if pat == '' else expand(pat)


def ids_of(net):
    m = IDS.search(net or '')
    if not m:
        return frozenset()
    pats = re.findall(r'"([^"]*)"', m.group(1))
    r = set()
    for p in pats:
        alts = [p] if '|' not in p or '(' in p else p.split('|')
        for a in alts:
            try:
                r |= {int(x, 16) for x in expand(a)}
            except ValueError:
                pass
    return frozenset(r)


def parse(path):
    es, labels = [], {}
    for raw in open(path, encoding='utf-8'):
        s = raw.strip()
        m = re.match(r'^(\d+(?:\.\d+)?)\s+label\s+"([^"]+)"', s)
        if m:
            labels[m.group(2)] = float(m.group(1))
            continue
        m = LINE.match(s)
        if not m or s.startswith('#'):
            continue
        t, name, off, kind, net, rest = m.groups()
        w = re.search(r'window\s+([\d.]+)(?:\s*,\s*([\d.]+))?', rest)
        before, after = 2.5, 2.5
        if w:
            before = float(w.group(1)); after = float(w.group(2) or w.group(1))
            if not w.group(2):
                before = after = before / 2
        j = re.search(r'(force)?jump\s+("([^"]+)"|[\d.]+)', rest)
        jump = None if not j else (j.group(3) or float(j.group(2)))
        es.append(Entry(float(t), name, kind or '', ids_of(net), not off and bool(kind), before, after, jump, bool(j and j.group(1))))
    for e in es:
        if isinstance(e.jump, str):
            e.jump = labels.get(e.jump)
    return sorted(es, key=lambda e: e.t)


KIND = {'aoe': 'r', 'bleedAoe': 'r', 'bigAoe': 'R', 'hpTo1Aoe': 'R', 'tankBuster': 'b', 'tankBusterSwap': 'b', 'sharedTankBuster': 'b', 'tankCleave': 'b'}


def marks(src):
    """{action id: r raidwide | R big raidwide | b tankbuster} from the callouts of one duty file"""
    out = {}
    for block in re.split(r"\n\s*\{\s*\n\s*id: '", src)[1:]:
        m = re.search(r'(?:Responses\.|output\.|Outputs\.)(' + '|'.join(KIND) + r')\b', block)
        n = re.search(r"netRegex:\s*\{[^}]*?\bid:\s*(\[[^\]]*\]|'[^']*')", block)
        ty = re.search(r"type:\s*'(\w+)'", block)
        if m and n and ty and ty.group(1) in ('StartsUsing', 'Ability'):
            for pat in re.findall(r"'([^']*)'", n.group(1)):
                for x in expand(pat):
                    try: out[int(x, 16)] = KIND[m.group(1)]
                    except ValueError: pass
    return out


def load(repo, with_marks=False):
    zid = {k: int(v) for k, v in re.findall(r"'(\w+)':\s*(\d+)", open(os.path.join(repo, 'resources', 'zone_id.ts'), encoding='utf-8').read())}
    out = {}
    base = os.path.join(repo, 'ui', 'raidboss', 'data')
    for d, _, fs in os.walk(base):
        for f in fs:
            if not f.endswith('.ts'):
                continue
            src = open(os.path.join(d, f), encoding='utf-8').read()
            z, t = re.search(r'zoneId:\s*ZoneId\.(\w+)', src), re.search(r"timelineFile:\s*'([^']+)'", src)
            if z and t and z.group(1) in zid and os.path.exists(os.path.join(d, t.group(1))):
                out[zid[z.group(1)]] = (t.group(1)[:-4], parse(os.path.join(d, t.group(1))), os.path.basename(d)) + ((marks(src),) if with_marks else ())
    return out


if __name__ == '__main__':
    import sys
    tl = load(sys.argv[1])
    print(len(tl), 'duties with a timeline;', sum(len(e) for _, e, _ in tl.values()), 'entries')
    for z in (952, 1198, 1208):
        n, es, _ = tl[z]
        print(z, n, len(es), [(e.t, e.name, len(e.ids)) for e in es[:6]])
