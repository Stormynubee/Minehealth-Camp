"""Build the original bitmap-style Campfire display face. Each pair encodes one row."""
from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.ttLib import TTFont
from io import BytesIO
from pathlib import Path
import base64
rows="""0e11111f111111 1e11111e11111e 0f10101010100f 1e11111111111e 1f10101e10101f 1f10101e101010 0f10101311110f 1111111f111111 07020202020207 0701010101110e 11121418141211 1010101010101f 111b1515111111 11191513111111 0e11111111110e 1e11111e101010 0e11111115120d 1e11111e141211 0f10100e01011e 1f040404040404 1111111111110e 11111111110a04 1111111515150a 11110a040a1111 1111110a040404 1f01020408101f
00000e011f110f 10101e1111111e 00000f1010100f 01010f1111110f 00000e111f100f 0304040e040404 00000f1111110f010e 10101e11111111 01000101010101 010003010101010106 0808090a0c0a09 02020202020201 00001a15151515 00001e11111111 00000e1111110e 00001e1111111e1010 00000f1111110f0101 00000b0c080808 00000f100e011e 04040e04040403 0000111111110f 00001111110a04 0000111115150a 0000110a040a11 0000111111110f010e 00001f0204081f
0e11131319110e 040c040404040e 1e01010e10101f 1e01010e01011e 02060a121f0202 1f10101e01011e 0e10101e11110e 1f010102040808 0e11110e11110e 0e11110f01010e
01010101010001 0e110102040004 00000000000001 0000000000020204 00020000020000 0000000f000000 0004041f040400 01020404040810 00000204080000 02020200000000 02020000000000 040e0e1f0e0e04 02040808080402 08040202020408 00000800000000 11010204081011"""
chars="ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789!?.,:-+/>'’*()·%"
vals=rows.split()
assert len(chars)==len(vals)
glyphs={};metrics={};cmap={}
def add(name,rows,tab=0):
 pen=TTGlyphPen(None);cells=set()
 for y,r in enumerate(bytes.fromhex(rows)):
  for x in range(5):
   if r&(16>>x):cells.add((x,y))
 left=min((x for x,y in cells),default=0)
 width=max((x for x,y in cells),default=0)-left+1
 for x,y in cells:
  a,b=(x-left)*100+34,(6-y)*100
  w=100 if (x+1,y) in cells else 123
  h=100 if (x,y-1) in cells else 123
  pen.moveTo((a,b));pen.lineTo((a,b+h));pen.lineTo((a+w,b+h));pen.lineTo((a+w,b));pen.closePath()
 glyphs[name]=pen.glyph();metrics[name]=(tab or (width*100+116),34 if cells else 0)
add('.notdef','07050505050507');add('space','',336);cmap[32]='space'
for ch,val in zip(chars,vals):
 name='uni%04X'%ord(ch);cmap[ord(ch)]=name;add(name,val,616 if ch.isdigit() else 0)
f=FontBuilder(1000,isTTF=True)
f.setupGlyphOrder(list(glyphs));f.setupCharacterMap(cmap);f.setupGlyf(glyphs);f.setupHorizontalMetrics(metrics)
f.setupHorizontalHeader(ascent=840,descent=-230)
f.setupNameTable(dict(familyName='Campfire',styleName='Regular',uniqueFontIdentifier='Minehealth-Campfire',fullName='Campfire Regular',psName='Campfire-Regular'))
f.setupOS2(sTypoAscender=840,sTypoDescender=-230,usWinAscent=840,usWinDescent=230,sCapHeight=723,sxHeight=523)
f.setupPost();f.setupMaxp();f.font.flavor='woff2'
out=BytesIO();f.save(out)
Path("src/face.css").write_text("@font-face{font-family:Campfire;src:url(data:font/woff2;base64,"+base64.b64encode(out.getvalue()).decode()+") format('woff2');font-display:swap;font-weight:100 1000}")
