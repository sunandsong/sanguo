"""上传前压图（只对上传用的副本跑，原图不动）：
  先缩一半：手绘图（Map/Art，界面九宫格 ui_ 除外）和人偶部件（Puppets）长宽各缩一半，文件名加 @h（如 title_bg@h.jpg），
    游戏按 @h 知道这张缩过，人偶部件按原尺寸摆（Remote.PixelScale）。像素图块、很小的图不缩
  Map/Art 下完全不透明的手绘整图 → JPG（质量 90），删掉 png，Remote.cs 按清单（云上全部文件，带扩展名）知道请求 .jpg 还是 .png
  其余 png → pngquant 有损调色板（质量够不上 80 或反而变大就保持原样）
像素图块（Map/ 下非 Art）不转 JPG：JPG 的块状噪点在点采样下很扎眼。
用法：python3 compress_art.py <目录> <清单输出路径>"""
import sys, pathlib, subprocess
import numpy as np
from PIL import Image

root, out = pathlib.Path(sys.argv[1]), pathlib.Path(sys.argv[2])


def should_half(rel):
    """rel：相对路径、不带扩展名。upload_art.py 也用这个判断。"""
    return (rel.startswith('Map/Art/') and not rel.startswith('Map/Art/ui_')) or rel.startswith('Puppets/')


halved = 0
for f in sorted(list(root.rglob('*.png')) + list(root.rglob('*.jpg'))):
    rel = f.relative_to(root).with_suffix('').as_posix()
    if not should_half(rel) or rel.endswith('@h'):
        continue
    im = Image.open(f)
    if max(im.size) < 32:
        continue
    im.load()
    small = im.resize((max(1, im.width // 2), max(1, im.height // 2)), Image.LANCZOS)
    dst = f.with_name(f.stem + '@h' + f.suffix)
    if f.suffix == '.jpg':
        small.convert('RGB').save(dst, 'JPEG', quality=90)
    else:
        small.save(dst)
    f.unlink()
    halved += 1
print(halved, '张缩一半')

jpgs, pngs = [], []
for f in sorted(root.rglob('*.png')):
    rel = f.relative_to(root).with_suffix('').as_posix()
    im = Image.open(f)
    if rel.startswith('Map/Art/') and (im.mode == 'RGB' or np.asarray(im.convert('RGBA'))[..., 3].min() == 255):
        im.convert('RGB').save(f.with_suffix('.jpg'), 'JPEG', quality=90)
        f.unlink()
        jpgs.append(rel)
    else:
        pngs.append(str(f))
for i in range(0, len(pngs), 100):
    # 退出码 98/99 = 压了反而大 / 质量不够，原文件保留，不算错
    subprocess.run(['pngquant', '--quality=80-98', '--speed', '1', '--force', '--skip-if-larger', '--ext', '.png'] + pngs[i:i + 100])
out.write_text('\n'.join(sorted(f.relative_to(root).as_posix() for f in root.rglob('*') if f.is_file())) + '\n')   # 云上全部文件清单
print(len(jpgs), '张转 JPG，', len(pngs), '张 pngquant')
