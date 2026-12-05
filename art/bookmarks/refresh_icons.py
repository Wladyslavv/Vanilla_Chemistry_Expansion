# Handbook page icons (Textures/Paper/icon_*.png) are copies of item sprites; 16 px items are blown up 3x so they
# match the 48 px machine icons beside them. Re-run after redrawing an item, then draw_bookmarks.py and
# draw_side_tab.py, whose tabs paste these icons. With a vanilla sprite folder it also reports which vanilla copies
# in Textures/Paper differ from the game's current sprites (and refreshes them).
# usage: python refresh_icons.py PROJECT_DIR [VANILLA_SPRITES_DIR]
import os
import sys
from PIL import Image

ROOT = sys.argv[1]
VANILLA = sys.argv[2] if len(sys.argv) > 2 else None
PAPER = os.path.join(ROOT, 'Textures', 'Paper')
ITEMS = os.path.join(ROOT, 'Textures', 'Items')

# page icon -> (item sprite, scale)
ICONS = {
    'icon_electrolyzer': ('vce_electrolyzer', 1),
    'icon_fermenter': ('vce_fermenter', 1),
    'icon_beer': ('ia_beer_keg', 1),
    'icon_crackine': ('vce_crackine_vial', 1),
    'icon_lantern': ('vce_chili', 1),
    'icon_nuclear_waste': ('nc_opened_waste', 1),
    'icon_antibiotic': ('vce_antibiotic', 3),
    'icon_strain': ('vce_strain', 3),
    'icon_strain_frozen': ('vce_strain_frozen', 1),
    'icon_dream_toxin': ('dream_toxin_injector', 1),
    'icon_artificial_meat': ('vce_artificial_meat', 1),
    'icon_meat_cells': ('vce_meat_cells_half', 2),
    'icon_fermenter_meat': ('vce_fermenter_meat', 1),
    'icon_hplc': ('vce_hplc', 1),
}
VANILLA_COPIES = ['blender_b', 'chem_finisher_b', 'chem_module', 'evaporator_b', 'fridge', 'heating_plate_b',
                  'chemical1', 'dream_cap']


def same(a, b):
    return a.size == b.size and a.tobytes() == b.tobytes()


def refresh(name, source):
    path = os.path.join(PAPER, name + '.png')
    old = Image.open(path).convert('RGBA') if os.path.exists(path) else None
    if old is not None and same(old, source):
        print('unchanged', name)
        return
    source.save(path)
    print('updated  ', name, source.size)


for icon, (item, scale) in sorted(ICONS.items()):
    im = Image.open(os.path.join(ITEMS, item + '.png')).convert('RGBA')
    if scale != 1:
        im = im.resize((im.width * scale, im.height * scale), Image.NEAREST)
    refresh(icon, im)

if VANILLA:
    for name in VANILLA_COPIES:
        refresh(name, Image.open(os.path.join(VANILLA, name + '.png')).convert('RGBA'))
