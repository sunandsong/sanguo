using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 上传前把 png / jpg 转成 GPU 直接能用的 ASTC（显存小 8～9 倍，手机上也不用再解码 png）。由 Tools/upload_art.py 用 Unity 命令行调用：
///   Unity -batchmode -nographics -projectPath Tools/texenc -executeMethod TexEnc.Run -texDir 目录 -quit
/// 目录下 Map/Art（界面九宫格 ui_ 除外）和 Puppets 的每张图旁边多写一个同名 .astc，原图留着给不支持 ASTC 的手机。
/// .astc 格式（游戏里 Remote.Decode 读）：16 字节头「LBT1」+ 宽 + 高（int32 小端）+ 格式（0 = 6x6，1 = 8x8）+ mip 层数 + 2 字节空，后面是 Unity 的原始纹理数据。
/// 不透明的整图（jpg：地图底图、背景）用 8x8、不带 mipmap（都是放大着画）；带透明的（物件、人偶部件、图标）用 6x6 带 mipmap（画得小）。
/// </summary>
public static class TexEnc
{
    public static void Run()
    {
        string dir = Arg("-texDir");
        int n = 0, fail = 0;
        foreach (var f in Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories))
        {
            string ext = Path.GetExtension(f).ToLowerInvariant();
            if (ext != ".png" && ext != ".jpg") continue;
            string rel = f.Substring(dir.Length).TrimStart('/').Replace('\\', '/');
            if (!(rel.StartsWith("Map/Art/") && !rel.StartsWith("Map/Art/ui_")) && !rel.StartsWith("Puppets/")) continue;
            try
            {
                bool opaque = ext == ".jpg";
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, !opaque);
                if (!t.LoadImage(File.ReadAllBytes(f))) throw new Exception("读不出图");
                var fmt = opaque ? TextureFormat.ASTC_8x8 : TextureFormat.ASTC_6x6;
                EditorUtility.CompressTexture(t, fmt, TextureCompressionQuality.Normal);
                if (t.format != fmt) throw new Exception("压缩失败，格式是 " + t.format);
                var raw = t.GetRawTextureData();
                using (var w = new BinaryWriter(File.Create(Path.ChangeExtension(f, ".astc"))))
                {
                    w.Write(new[] { (byte)'L', (byte)'B', (byte)'T', (byte)'1' });
                    w.Write(t.width);
                    w.Write(t.height);
                    w.Write((byte)(opaque ? 1 : 0));
                    w.Write((byte)t.mipmapCount);
                    w.Write((short)0);
                    w.Write(raw);
                }
                UnityEngine.Object.DestroyImmediate(t);
                Verify(Path.ChangeExtension(f, ".astc"));
                n++;
            }
            catch (Exception e) { fail++; Debug.LogError("TEXENC 失败 " + rel + "：" + e.Message); }
        }
        Debug.Log("TEXENC 完成 " + n + " 张，失败 " + fail + " 张");
        EditorApplication.Exit(0);
    }

    /// <summary>照游戏里 Remote.Decode 的读法读回来，长度对不上 LoadRawTextureData 会抛异常。</summary>
    static void Verify(string path)
    {
        var b = File.ReadAllBytes(path);
        int w = BitConverter.ToInt32(b, 4), h = BitConverter.ToInt32(b, 8), mips = b[13];
        var t = new Texture2D(w, h, b[12] == 1 ? TextureFormat.ASTC_8x8 : TextureFormat.ASTC_6x6, mips, false);
        var raw = new byte[b.Length - 16];
        Buffer.BlockCopy(b, 16, raw, 0, raw.Length);
        t.LoadRawTextureData(raw);
        t.Apply(false, true);
        UnityEngine.Object.DestroyImmediate(t);
    }

    static string Arg(string name)
    {
        var a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return Path.GetFullPath(a[i + 1]);
        throw new Exception("缺参数 " + name);
    }
}
