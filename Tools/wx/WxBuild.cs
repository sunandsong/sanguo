using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using WeChatWASM;

public static class WxBuild
{
    // 命令行导出微信小游戏到 Build/wxgame（webgl + minigame 两个目录）。由 Tools/build_wx.sh 拷进 Build/_wxproj 再跑
    public static void Build()
    {
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Main.unity", true) };
        var c = WXConvertCore.config;
        c.ProjectConf.projectName = "刘备英雄传";
        c.ProjectConf.Appid = "wxd2614ebe0d3da219";
        c.ProjectConf.DST = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../../wxgame"));   // Build/_wxproj/Assets → Build/wxgame
        c.ProjectConf.relativeDST = "../wxgame";
        c.ProjectConf.CDN = Environment.GetEnvironmentVariable("WX_CDN") ?? "";
        c.CompileOptions.Webgl2 = true;            // Unity 6 只出 WebGL2；不勾的话模板按 WebGL1 建上下文，拿不到设备（NullGfxDevice），加载完黑屏
        c.ProjectConf.compressDataPackage = true;  // 首包资源包 brotli 压缩（.bin.br），从云上下得快
        c.ProjectConf.bundlePathIdentifier = "StreamingAssets;liubei/;";   // 云上的图（Remote.cs）也走微信的文件缓存，下过一次就不再下
        var f = c.ProjectConf.GetType().GetField("Orientation");
        f.SetValue(c.ProjectConf, Enum.Parse(f.FieldType, Enum.GetNames(f.FieldType).First(n => n.StartsWith("Portrait"))));
        // 界面用 IMGUI，内置 GUISkin 是 MonoBehaviour 资源，要 MonoScript（类 ID 115）；剥引擎代码会把它剥掉，
        // 运行时刷「Could not produce class with ID 115」「Copied style is null」，所以关掉
        PlayerSettings.stripEngineCode = false;
        // 版本号只在 Tools/wx/version.txt 写一处：首页、关于我们显示它（Application.version），上传微信也用它
        PlayerSettings.bundleVersion = System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath, "../../../Tools/wx/version.txt")).Trim();
        EditorUtility.SetDirty(c);
        AssetDatabase.SaveAssets();
        var r = WXConvertCore.DoExport();
        Debug.Log("WXEXPORT " + r);
        EditorApplication.Exit(r == WXConvertCore.WXExportError.SUCCEED ? 0 : 1);
    }
}
