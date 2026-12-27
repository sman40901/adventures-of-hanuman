"""Makes the sheet "hanuman_asleep" (the hurt child, lying with closed eyes) from the standing picture of the film sheet.
Run from the project folder: python Tools/ChildModel/asleep.py"""
import json
from PIL import Image, ImageDraw

RES = 'Assets/Hanuman/Resources/'
HERO = RES + 'Packs/film/Sheets/hero'
SKIN, LASH, FINE = (196, 116, 84, 255), (58, 34, 26, 255), 8

info = json.load(open(HERO + '.json'))
f = next(f for f in info['frames'] if f['name'] == 'idle_0')
box = (f['x'], f['y'], f['x'] + f['w'], f['y'] + f['h'])
art = Image.open(HERO + '.png').convert('RGBA').crop(box).transpose(Image.ROTATE_90)
nor = Image.open(HERO + '_n.png').convert('RGBA').crop(box).transpose(Image.ROTATE_90)
# Turned a quarter to the left, what pointed right now points up, and what pointed down points right.
r, g, b, a = nor.split()
nor = Image.merge('RGBA', (g, r.point(lambda v: 255 - v), b, a))

lids = Image.new('RGBA', (art.width * FINE, art.height * FINE))
d = ImageDraw.Draw(lids)
k = lambda *v: [n * FINE for n in v]
d.ellipse(k(65, 42.5, 83, 57), fill=SKIN)
d.arc(k(64, 41, 81, 58), -62, 62, fill=LASH, width=int(1.7 * FINE))
d.ellipse(k(66.5, 32, 82, 37.4), fill=SKIN)
d.arc(k(66, 31, 80, 38), -60, 60, fill=LASH, width=int(1.3 * FINE))
lids = lids.resize(art.size, Image.LANCZOS)
clear = art.getchannel('A')
art.alpha_composite(lids)
art.putalpha(clear)

art.save(RES + 'Sheets/hanuman_asleep.png')
nor.save(RES + 'Sheets/hanuman_asleep_n.png')
json.dump({'name': 'hanuman_asleep', 'lit': True, 'scale': info['scale'], 'width': art.width, 'height': art.height,
           'frames': [{'name': 'lie', 'x': 0, 'y': 0, 'w': art.width, 'h': art.height, 'ox': art.width // 2, 'oy': art.height - 4}], 'clips': []},
          open(RES + 'Sheets/hanuman_asleep.json', 'w'), indent=1)
