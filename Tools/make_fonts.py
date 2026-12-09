"""生成游戏界面字体（Resources/ChineseFont.ttf + Resources/Fonts/FallbackFont.ttf）。
  ChineseFont   = 阿里妈妈方圆体（阿里巴巴免费商用字体，fonts.alibabagroup.com）可变字体取 Medium-Round（字重 500、圆角 100）的静态实例
  FallbackFont  = 思源黑体 Noto Sans SC（SIL OFL 1.1，github.com/google/fonts）字重 500，只留方圆体没有的字（「惇」、▼ 这些）
两个分开放：OFL 要求用了它字形的字体也按 OFL 发布，所以不合并进方圆体；Unity 里把 FallbackFont 设成 ChineseFont 的后备字体（.meta 的 fallbackFontReferences），缺字时自动用它。
微信包打包时 subset_fonts.py 会再裁到游戏里实际用到的字。
用法：python3 make_fonts.py <AlimamaFangYuanTiVF.ttf> <NotoSansSC[wght].ttf>"""
import sys, pathlib
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer
from fontTools import subset

RES = pathlib.Path(__file__).resolve().parent.parent / 'Assets/LiuBeiRPG/Resources'
fy_path, noto_path = sys.argv[1], sys.argv[2]


def rename(font, family, style):
    n = font['name']
    full = f'{family} {style}'
    for nid, val in ((1, family), (2, 'Regular'), (4, full), (6, full.replace(' ', '-')), (16, family), (17, style)):
        n.setName(val, nid, 3, 1, 0x409)
        n.setName(val, nid, 1, 0, 0)


fy = instancer.instantiateVariableFont(TTFont(fy_path), {'wght': 500, 'BEVL': 100})
rename(fy, 'Alimama FangYuanTi', 'Medium Round')
fy.save(RES / 'ChineseFont.ttf')
have = set(fy.getBestCmap())

noto = instancer.instantiateVariableFont(TTFont(noto_path), {'wght': 500})
ranges = [(0xA0, 0x24F), (0x2000, 0x2BFF), (0x3000, 0x303F), (0x3400, 0x4DBF), (0x4E00, 0x9FFF), (0xF900, 0xFAFF), (0xFF00, 0xFFEF)]
need = [cp for cp in noto.getBestCmap() if cp not in have and any(a <= cp <= b for a, b in ranges)]
opts = subset.Options()
opts.layout_features = ['*']
opts.notdef_outline = True
opts.name_IDs = ['*']
s = subset.Subsetter(opts)
s.populate(unicodes=need)
s.subset(noto)
rename(noto, 'LiuBei Fallback', 'Medium')   # OFL：衍生字体不能再叫保留名 Source / Noto
noto.save(RES / 'Fonts/FallbackFont.ttf')
print('ChineseFont', len(have), '字；FallbackFont 补', len(need), '字')
