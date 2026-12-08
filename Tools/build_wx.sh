#!/bin/zsh
# 打微信小游戏：把工程同步进 Build/_wxproj（那边装了微信转换插件、WebGL 设置，ProjectSettings 不动），
# 同步时剥掉 Resources 里的 png（运行时从云上下，见 Remote.cs、upload_art.sh），再命令行导出到 Build/wxgame。
set -e
P=$(cd "$(dirname $0)/.." && pwd)
W=$P/Build/_wxproj
# 引擎包和 Unity 的位置随机器不同，环境变量可覆盖；默认先找 sanguoguge，没有就找和本仓库并排的 rpgguge
ENGINE=${ENGINE:-$HOME/Desktop/sanguoguge/Packages/com.sunandsong.puppet}
[ -d $ENGINE ] || ENGINE=$P/../rpgguge/Packages/com.sunandsong.puppet
UNITY=${UNITY:-$(ls -d /Applications/Unity/Hub/Editor/6000.3.*/Unity.app/Contents/MacOS/Unity | tail -1)}
NOPNG=(--exclude='/Resources/**.png' --exclude='/Resources/**.png.meta' --delete-excluded)
rsync -a --delete $NOPNG --exclude='/Resources/Audio/bgm_*' $P/Assets/LiuBeiRPG/ $W/Assets/LiuBeiRPG/   # 背景音乐也在云上（Remote.Audio）
rsync -a --delete --include='/Resources/Puppets/liubei/side/*' $NOPNG $ENGINE/Runtime/ $W/Packages/com.sunandsong.puppet/Runtime/   # 引擎嵌进来，才能只剥这边的图；刘备侧面留在包里（加载页上的小人）
rsync -a --delete $ENGINE/ --exclude=/Runtime $W/Packages/com.sunandsong.puppet/
sed -i '' '/"com.sunandsong.puppet": "file:/d' $W/Packages/manifest.json
python3 $P/Tools/wx/subset_fonts.py $W   # 字体裁到游戏里用到的字（22MB → 1.5MB）
cp $P/Tools/wx/WxBuild.cs $W/Assets/Editor/
cp $P/Tools/wx/WxGlue.cs $W/Assets/
WX_CDN=${WX_CDN:-https://7265-renshengqingdan-d9fc03opf3bac6ba-1478597699.tcb.qcloud.la/liubei/wxgame} $UNITY -batchmode -projectPath $W -executeMethod WxBuild.Build -logFile $P/Build/wx_unity.log
python3 $P/Tools/wx/patch_minigame.py $P   # 启动加载页：背景图 + 进度条颜色
# 资源包也传到云存储（DATA_CDN 指向这里）。文件名按内容算，云上已有同名同大小的就不传（只改代码时常见）
cd $P/Build/wxgame/webgl && F=$(ls -t *.webgl.data.unityweb.bin.* | head -1)   # 压缩了是 .bin.br，没压缩是 .bin.txt
REMOTE=$(curl -sI "https://7265-renshengqingdan-d9fc03opf3bac6ba-1478597699.tcb.qcloud.la/liubei/wxgame/$F" | tr -d '\r' | awk -F': ' 'tolower($1)=="content-length"{print $2}')
if [ "$REMOTE" = "$(stat -f%z $F)" ]; then echo "资源包没变，云上已有 $F，跳过上传"; else
for i in 1 2 3 4 5 6; do tcb storage upload "$F" "liubei/wxgame/$F" -e renshengqingdan-d9fc03opf3bac6ba 2>&1 | grep -q "✖" || { echo "已上传 $F"; break; }; done
fi
