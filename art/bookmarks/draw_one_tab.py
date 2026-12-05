# Draws the tabs of the chapters named on the command line only, with draw_bookmarks.py's own code and colours, for
# when the vanilla sprites some other tabs use are not at hand.
# usage: python draw_one_tab.py PAPER_DIR OUT_DIR KEY [KEY ...]
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
PAPER, OUT, KEYS = sys.argv[1], sys.argv[2], sys.argv[3:]

with open(os.path.join(HERE, 'draw_bookmarks.py'), encoding='utf-8') as f:
    source = f.read()
# Everything up to the loop that draws every tab: the constants, TABS and the drawing functions.
source = source[:source.index('os.makedirs(OUT')]
sys.argv = ['draw_bookmarks.py', PAPER, PAPER, OUT, os.devnull]
scope = {'__name__': 'draw_bookmarks'}
exec(compile(source, 'draw_bookmarks.py', 'exec'), scope)

os.makedirs(OUT, exist_ok=True)
for key, fill, icon_name in scope['TABS']:
    if key not in KEYS:
        continue
    icon = scope['fit_icon'](scope['load_icon'](icon_name))
    for width, suffix in ((scope['TAB_W'], ''), (scope['TAB_W_ON'], '_on')):
        im = scope['tab'](fill, icon, width)
        im.save(os.path.join(OUT, 'vce_tab_' + key + suffix + '.png'))
    print(key, 'icon', icon.size)
