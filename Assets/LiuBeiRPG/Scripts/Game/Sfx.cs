using System.Collections.Generic;
using UnityEngine;

namespace LiuBeiRPG.Game
{
    /// <summary>
    /// 音效：Sfx.Play("swing") 播 Resources/Audio/swing（wav / mp3 / ogg 都行）。缺文件就不响。
    /// 文件清单和 AI 生成提示词见 ArtSrc/音效提示词.md。
    /// </summary>
    public static class Sfx
    {
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static AudioSource[] pool;
        static readonly Dictionary<string, float> lastAt = new Dictionary<string, float>();
        public static bool EffectsEnabled = true;

        /// <summary>pitch 在 1±jitter 里随机，连续同一个声（脚步、金币）听着不机械。同一个声 0.03 秒内只响一次。</summary>
        public static void Play(string name, float volume = 1f, float jitter = 0f)
        {
            if (!EffectsEnabled) return;
            AudioClip clip;
            if (!clips.TryGetValue(name, out clip)) clips[name] = clip = Resources.Load<AudioClip>("Audio/" + name);
            if (clip == null) return;
            float last;
            if (lastAt.TryGetValue(name, out last) && Time.unscaledTime - last < 0.03f) return;
            lastAt[name] = Time.unscaledTime;
            if (pool == null)
            {
                var go = new GameObject("Sfx");
                Object.DontDestroyOnLoad(go);
                pool = new AudioSource[10];
                for (int i = 0; i < pool.Length; i++) { pool[i] = go.AddComponent<AudioSource>(); pool[i].playOnAwake = false; }
            }
            // 先用空着的声道；都在响就掐快放完的那个，别掐掉胜利号角这种长的（结算时金币、经验一连串短音会把 10 个声道转一遍）
            AudioSource s = null;
            float best = -1f;
            for (int i = 0; i < pool.Length; i++)
            {
                var p = pool[i];
                if (!p.isPlaying) { s = p; break; }
                float done = p.clip == null ? 1f : p.time / p.clip.length;
                if (done > best) { best = done; s = p; }
            }
            s.clip = clip;
            s.volume = volume;
            s.pitch = 1f + Random.Range(-jitter, jitter);
            s.Play();
        }

        static AudioSource music;
        static string playing;
        const float MusicVolume = 0.25f;
        static bool musicEnabled = true;

        public static bool MusicEnabled
        {
            get { return musicEnabled; }
            set
            {
                if (musicEnabled == value) return;
                musicEnabled = value;
                // 只静音，音量照常走淡入淡出。
                if (music != null) music.mute = !value;
            }
        }

        /// <summary>背景音乐，每帧调，传这会儿该放哪首（Resources/Audio/bgm_xxx，null = 静音；本地没有就从云上下，见 Remote.Audio）。换曲：旧的 0.5 秒淡出，新的 1 秒淡入。</summary>
        public static void Music(string name)
        {
            if (music == null)
            {
                var go = new GameObject("Music");
                Object.DontDestroyOnLoad(go);
                music = go.AddComponent<AudioSource>();
                music.loop = true;
                music.playOnAwake = false;
                music.volume = 0f;
                music.mute = !musicEnabled;
            }
            float dt = Time.unscaledDeltaTime;
            if (name == playing && name != null && music.clip == null)
            {
                music.clip = Remote.Audio("Audio/" + name);   // 云上的曲子刚下完：这才开始放，照常淡入
                if (music.clip != null) { music.volume = 0f; music.Play(); }
                return;
            }
            if (name == playing) { music.volume = Mathf.MoveTowards(music.volume, MusicVolume, dt * MusicVolume); return; }
            music.volume -= dt * MusicVolume * 2f;
            if (music.volume > 0f && music.isPlaying) return;
            playing = name;
            music.clip = name == null ? null : Remote.Audio("Audio/" + name);   // 微信包里 bgm 在云上，没下完是 null，上面每帧再要
            music.volume = 0f;
            if (music.clip != null) music.Play(); else music.Stop();
        }
    }
}
