"""上传前压图（只对上传用的副本跑，原图不动）：
  先缩小（见 factor）：地图 / 物件 / 人偶部件长宽缩到 1/3，全屏大图和图标缩一半，文件名加 @dN（如 title_bg@d2.jpg），
    游戏按 @dN 知道这张缩了几倍，人偶部件按原尺寸摆（Remote.PixelScale）。界面九宫格、像素图块、很小的图不缩
  Map/Art 下完全不透明的手绘整图 → JPG（质量 80），删掉 png，Remote.cs 按清单（云上全部文件，带扩展名）知道请求 .jpg 还是 .png
  其余 png → pngquant 有损调色板（质量够不上 60 或反而变大就保持原样）
像素图块（Map/ 下非 Art）不转 JPG：JPG 的块状噪点在点采样下很扎眼。
用法：python3 compress_art.py <目录> <清单输出路径>"""
import sys, pathlib, subprocess
import numpy as np
from PIL import Image

root, out = pathlib.Path(sys.argv[1]), pathlib.Path(sys.argv[2])


# 缩小倍数（长宽各除以几）。界面九宫格、像素图块不缩（缩了边框变形、像素糊成团）；
# 全屏大图（首页、加载页、开场漫画）和小图标缩一半；地图、物件、人偶部件缩到 1/3（地图上画得小，糊一点看不出）
HALF = ('title_', 'load_', 'loading_', 'intro_', 'about_', 'end_bg', 'item_', 'tactic_', 'icon_', 'seal_', 'wechat_logo', 'dialogue', 'battle_disc', 'fx/', 'place_name', 'notice_board')


def factor(rel):
    """rel：相对路径、不带扩展名。"""
    if rel.startswith('Puppets/'):
        return 3
    if not rel.startswith('Map/Art/') or rel.startswith('Map/Art/ui_'):
        return 1
    return 2 if rel[len('Map/Art/'):].startswith(HALF) else 3


halved = 0
for f in sorted(list(root.rglob('*.png')) + list(root.rglob('*.jpg'))):
    rel = f.relative_to(root).with_suffix('').as_posix()
    n = factor(rel)
    if n == 1 or '@' in f.stem:
        continue
    im = Image.open(f)
    if max(im.size) // n < 16:
        continue
    im.load()
    small = im.resize((max(1, round(im.width / n)), max(1, round(im.height / n))), Image.LANCZOS)
    dst = f.with_name(f'{f.stem}@d{n}{f.suffix}')   # 游戏按 @dN 知道缩了几倍（Remote.PixelScale）
    if f.suffix == '.jpg':
        small.convert('RGB').save(dst, 'JPEG', quality=80)
    else:
        small.save(dst)
    f.unlink()
    halved += 1
print(halved, '张缩小')

jpgs, pngs = [], []
for f in sorted(root.rglob('*.png')):
    rel = f.relative_to(root).with_suffix('').as_posix()
    im = Image.open(f)
    if rel.startswith('Map/Art/') and (im.mode == 'RGB' or np.asarray(im.convert('RGBA'))[..., 3].min() == 255):
        im.convert('RGB').save(f.with_suffix('.jpg'), 'JPEG', quality=80)
        f.unlink()
        jpgs.append(rel)
    else:
        pngs.append(str(f))
for i in range(0, len(pngs), 100):
    # 退出码 98/99 = 压了反而大 / 质量不够，原文件保留，不算错
    subprocess.run(['pngquant', '--quality=60-85', '--speed', '1', '--force', '--skip-if-larger', '--ext', '.png'] + pngs[i:i + 100])
out.write_text('\n'.join(sorted(f.relative_to(root).as_posix() for f in root.rglob('*') if f.is_file())) + '\n')   # 云上全部文件清单
print(len(jpgs), '张转 JPG，', len(pngs), '张 pngquant')
