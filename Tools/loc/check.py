# The two languages: is there English for every Arabic phrase in the code?
#
# The game is written in Arabic. Loc.T() (Assets/_Game/Scripts/Core/Loc.cs) looks a phrase up in the English table
# (Core/LocTable.cs) when English is chosen in the settings. This lists the Arabic phrases in the scripts that have
# no row in the table yet, and the rows no phrase uses any more. In the Editor the game also logs
# "No English yet for: ..." the first time it shows such a phrase in English.
#
#   python Tools/loc/check.py
import io, os, re, sys

HERE = os.path.dirname(os.path.abspath(__file__))
SCRIPTS = os.path.join(os.path.dirname(os.path.dirname(HERE)), 'Assets', '_Game', 'Scripts')
if len(sys.argv) > 1: SCRIPTS = sys.argv[1]
lit = re.compile(r'"((?:[^"\\\n]|\\.)*)"')
letters = re.compile(r'[ء-يٮ-ۓ]')

table = io.open(os.path.join(SCRIPTS, 'Core', 'LocTable.cs'), encoding='utf-8').read()
keys = set(m.group(1) for m in re.finditer(r'^\s*\{ "((?:[^"\\\n]|\\.)*)", "', table, re.M))
found = {}
for dp, dn, fn in os.walk(SCRIPTS):
    rel = os.path.relpath(dp, SCRIPTS).replace(os.sep, '/')
    if rel.startswith('Editor') or rel.startswith('Tests'): continue
    for f in fn:
        if not f.endswith('.cs') or f == 'LocTable.cs': continue
        for i, line in enumerate(io.open(os.path.join(dp, f), encoding='utf-8').read().split('\n'), 1):
            if line.lstrip().startswith('//'): continue
            code = re.sub(r'\s//[^"]*$', '', line)                 # a trailing comment with no string in it
            for m in lit.finditer(code):
                if letters.search(m.group(1)): found.setdefault(m.group(1), '%s/%s:%d' % (rel, f, i))
missing = [k for k in found if k not in keys]
unused = [k for k in keys if k not in found]
out = io.open(sys.stdout.fileno(), 'w', encoding='utf-8', closefd=False)
for k in missing: out.write('no English: %s  "%s"\n' % (found[k], k))
for k in unused: out.write('not used any more: "%s"\n' % k)
out.write('%d rows, %d phrases in the code, %d without English, %d rows not used\n' % (len(keys), len(found), len(missing), len(unused)))
sys.exit(1 if missing else 0)
