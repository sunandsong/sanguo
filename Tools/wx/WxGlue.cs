using UnityEngine;
using WeChatWASM;

// 只在微信工程（Build/_wxproj）里有：给云存档接上 wx.login，换 openid 当身份；剪贴板接 wx.setClipboardData。由 Tools/build_wx.sh 拷过去。
static class WxGlue
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        LiuBeiRPG.Game.Cloud.GetCode = done => WX.Login(new LoginOption
        {
            success = r => done(r.code),
            fail = e => done(null),   // 拿不到就当游客
        });
        // 关于我们「点此复制邮箱」：WebGL 里 systemCopyBuffer 不通，用微信的剪贴板（成功时微信自己弹提示）
        LiuBeiRPG.Game.GameRoot.CopyText = text => WX.SetClipboardData(new SetClipboardDataOption { data = text });
        LiuBeiRPG.Game.GameRoot.Vibrate = () => WX.VibrateShort(new VibrateShortOption { type = "medium" });
        LiuBeiRPG.Game.GameRoot.VibrateTap = () => WX.VibrateShort(new VibrateShortOption { type = "light" });   // 按按钮时轻震
        LiuBeiRPG.Game.GameRoot.ExitGame = () => WX.ExitMiniProgram(new ExitMiniProgramOption());
        // 右上角胶囊的位置：后退钮（关于我们、读档页）要和它在同一行
        // 别在这里（场景加载前）直接调微信同步接口：SDK 可能还没就绪，出错会卡黑屏。第一次画按钮时再取
        LiuBeiRPG.Game.Gfx.CapsuleQuery = () =>
        {
            var cap = WX.GetMenuButtonBoundingClientRect();
            var sys = WX.GetSystemInfoSync();
            LiuBeiRPG.Game.Gfx.CapsuleCss = new Rect((float)cap.left, (float)cap.top, (float)cap.width, (float)cap.height);
            LiuBeiRPG.Game.Gfx.WindowWidthCss = (float)sys.windowWidth;
        };
    }
}
