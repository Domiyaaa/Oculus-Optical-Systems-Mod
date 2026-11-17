using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using UnityEngine;
using UnityEngine.Networking;

namespace SeeThroughAirframe
{
    internal enum StartupSfxFadeMode
    {
        FadeWithAnimation = 0,
        LetClipFinish = 1
    }

    // Loads and plays a single startup sound from the startupSFX folder.
    // Only relative filenames under that folder are accepted.
    internal sealed class StartupSfxPlayer
    {
        private const string FolderName = "startupSFX";

        private static readonly string[] SupportedExtensions =
        {
            ".ogg",
            ".wav",
            ".mp3"
        };

        private readonly Action<string> _log;
        private readonly List<string> _files = new List<string>();
        private MonoBehaviour _host;
        private AudioSource _source;
        private AudioClip _clip;
        private string _clipPath = string.Empty;
        private DateTime _clipWriteTime;
        private bool _loading;
        private bool _playRequested;
        private bool _testing;
        private int _loadGeneration;
        private float _trim = 1f;

        public StartupSfxPlayer(Action<string> log)
        {
            _log = log;
        }

        public string Status { get; private set; } = "disabled";
        public string LoadedPath => _clipPath;
        public bool IsLoaded => _clip != null;
        public bool IsPlaying => _source != null && _source.isPlaying;
        public bool IsTesting => _testing;
        public string MixerGroupName { get; private set; } = "none";
        public IList<string> Files => _files;

        public static string SoundRoot =>
            Path.Combine(
                Paths.PluginPath,
                "SeeThroughAirframe",
                FolderName);

        public void Initialize(MonoBehaviour host)
        {
            if (_host != null || host == null)
            {
                return;
            }

            _host = host;
            GameObject go = new GameObject("StartupSfxSource");
            go.transform.SetParent(host.transform, false);
            _source = go.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = false;
            _source.spatialBlend = 0f;
            _source.ignoreListenerPause = true;
            ApplyMixerGroup();
            ScanFiles();
        }

        public void ScanFiles()
        {
            _files.Clear();
            try
            {
                if (!Directory.Exists(SoundRoot))
                {
                    Directory.CreateDirectory(SoundRoot);
                }

                string[] files = Directory.GetFiles(SoundRoot);
                for (int i = 0; i < files.Length; i++)
                {
                    string extension = Path.GetExtension(files[i]);
                    if (IsSupportedExtension(extension))
                    {
                        _files.Add(Path.GetFileName(files[i]));
                    }
                }

                _files.Sort(StringComparer.OrdinalIgnoreCase);
            }
            catch (Exception exception)
            {
                Status = "scan failed: " + exception.Message;
                _log?.Invoke("Startup SFX scan failed: " + exception.Message);
            }
        }

        public string ResolvePath(string configuredPath)
        {
            ScanFiles();
            string candidate = ResolveConfiguredPath(configuredPath);
            if (!string.IsNullOrEmpty(candidate))
            {
                return candidate;
            }

            string preferred = null;
            string first = null;
            for (int i = 0; i < _files.Count; i++)
            {
                string name = _files[i];
                if (first == null)
                {
                    first = name;
                }

                if (Path.GetFileNameWithoutExtension(name).StartsWith(
                        "startup",
                        StringComparison.OrdinalIgnoreCase))
                {
                    preferred = name;
                    break;
                }
            }

            return ResolveConfiguredPath(preferred ?? first);
        }

        private string ResolveConfiguredPath(string configuredPath)
        {
            if (string.IsNullOrWhiteSpace(configuredPath))
            {
                return null;
            }

            string name = configuredPath.Trim();
            if (Path.IsPathRooted(name) ||
                name.IndexOf("..", StringComparison.Ordinal) >= 0)
            {
                Status = "absolute/outside path rejected";
                return null;
            }

            string fullPath;
            try
            {
                fullPath = Path.GetFullPath(Path.Combine(SoundRoot, name));
            }
            catch
            {
                return null;
            }

            string root = Path.GetFullPath(SoundRoot)
                .TrimEnd(
                    Path.DirectorySeparatorChar,
                    Path.AltDirectorySeparatorChar) +
                Path.DirectorySeparatorChar;
            if (!fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase) ||
                !File.Exists(fullPath) ||
                !IsSupportedExtension(Path.GetExtension(fullPath)))
            {
                return null;
            }

            return fullPath;
        }

        private static bool IsSupportedExtension(string extension)
        {
            for (int i = 0; i < SupportedExtensions.Length; i++)
            {
                if (string.Equals(
                        extension,
                        SupportedExtensions[i],
                        StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static AudioType AudioTypeFor(string path)
        {
            string extension = Path.GetExtension(path);
            if (string.Equals(extension, ".ogg", StringComparison.OrdinalIgnoreCase))
            {
                return AudioType.OGGVORBIS;
            }

            if (string.Equals(extension, ".mp3", StringComparison.OrdinalIgnoreCase))
            {
                return AudioType.MPEG;
            }

            return AudioType.WAV;
        }

        public void Play(
            string configuredPath,
            float trim,
            StartupSfxFadeMode fadeMode,
            bool force = false)
        {
            if (!force && _host == null)
            {
                return;
            }

            if (!force)
            {
                _testing = false;
            }

            Initialize(_host);
            if (_source == null)
            {
                return;
            }

            _trim = Mathf.Clamp01(trim);
            _source.volume = _trim;
            string path = ResolvePath(configuredPath);
            if (string.IsNullOrEmpty(path))
            {
                Status = _files.Count == 0
                    ? "no supported files"
                    : "file not found";
                _source.Stop();
                return;
            }

            ApplyMixerGroup();
            if (_clip != null &&
                string.Equals(_clipPath, path, StringComparison.OrdinalIgnoreCase) &&
                _clipWriteTime == File.GetLastWriteTimeUtc(path))
            {
                PlayLoaded();
                return;
            }

            if (_source != null &&
                !string.Equals(_clipPath, path, StringComparison.OrdinalIgnoreCase))
            {
                _source.Stop();
            }

            int generation = ++_loadGeneration;
            _loading = true;
            _playRequested = true;
            _host.StartCoroutine(LoadAndPlay(path, generation));
        }

        private IEnumerator LoadAndPlay(
            string path,
            int generation)
        {
            _loading = true;
            _playRequested = true;
            Status = "loading " + Path.GetFileName(path);
            AudioType audioType = AudioTypeFor(path);
            using (UnityWebRequest request =
                   UnityWebRequestMultimedia.GetAudioClip(
                       new Uri(path).AbsoluteUri,
                       audioType))
            {
                DownloadHandlerAudioClip handler =
                    request.downloadHandler as DownloadHandlerAudioClip;
                if (handler != null)
                {
                    handler.streamAudio = false;
                }

                yield return request.SendWebRequest();
                if (generation != _loadGeneration)
                {
                    yield break;
                }

                if (request.result != UnityWebRequest.Result.Success)
                {
                    Status = "decode failed: " + request.error;
                    _log?.Invoke(
                        "Startup SFX load failed for '" +
                        Path.GetFileName(path) + "': " + request.error);
                    _loading = false;
                    _playRequested = false;
                    yield break;
                }

                AudioClip clip = null;
                try
                {
                    clip = DownloadHandlerAudioClip.GetContent(request);
                }
                catch (Exception exception)
                {
                    Status = "decode failed: " + exception.Message;
                    _log?.Invoke(
                        "Startup SFX decode failed for '" +
                        Path.GetFileName(path) + "': " +
                        exception.Message);
                }

                if (generation != _loadGeneration)
                {
                    if (clip != null)
                    {
                        UnityEngine.Object.Destroy(clip);
                    }

                    yield break;
                }

                if (clip == null)
                {
                    if (!Status.StartsWith("decode failed", StringComparison.Ordinal))
                    {
                        Status = "decode failed: empty clip";
                    }

                    _loading = false;
                    _playRequested = false;
                    yield break;
                }

                if (_clip != null)
                {
                    UnityEngine.Object.Destroy(_clip);
                }

                _clip = clip;
                _clipPath = path;
                _clipWriteTime = File.GetLastWriteTimeUtc(path);
                Status = "loaded " + Path.GetFileName(path) +
                         " (" + clip.length.ToString("0.0") + "s)";
                _log?.Invoke(
                    "Startup SFX loaded: " + Path.GetFileName(path) +
                    " (" + clip.length.ToString("0.0") + "s)");
            }

            _loading = false;
            if (_playRequested)
            {
                PlayLoaded();
            }
        }

        private void PlayLoaded()
        {
            if (_source == null || _clip == null || !_playRequested)
            {
                return;
            }

            _source.Stop();
            _source.clip = _clip;
            _source.volume = _trim;
            _source.loop = false;
            _source.Play();
            Status = "playing " + Path.GetFileName(_clipPath);
        }

        public void Tick(
            bool startupActive,
            float startupProgress,
            StartupSfxFadeMode fadeMode,
            float trim)
        {
            if (_source == null)
            {
                return;
            }

            _trim = Mathf.Clamp01(trim);
            if (_testing)
            {
                _source.volume = _trim;
                if (!_source.isPlaying && !_loading)
                {
                    _testing = false;
                }

                return;
            }

            if (fadeMode == StartupSfxFadeMode.FadeWithAnimation)
            {
                if (!startupActive)
                {
                    Stop();
                    return;
                }

                float volume = _trim * (1f - Mathf.Clamp01(startupProgress));
                _source.volume = volume;
            }
            else
            {
                _source.volume = _trim;
                if (!_source.isPlaying && _playRequested && !_loading)
                {
                    _playRequested = false;
                }
            }
        }

        public void Stop()
        {
            _testing = false;
            _playRequested = false;
            _loadGeneration++;
            if (_source != null)
            {
                _source.Stop();
            }

            if (!_loading)
            {
                Status = _clip != null ? "ready" : "idle";
            }

            _loading = false;
        }

        public void Test(string configuredPath, float trim, StartupSfxFadeMode fadeMode)
        {
            Initialize(_host);
            _playRequested = true;
            Play(configuredPath, trim, fadeMode, true);
            _testing = true;
        }

        public void Reload()
        {
            Stop();
            if (_clip != null)
            {
                UnityEngine.Object.Destroy(_clip);
                _clip = null;
            }

            _clipPath = string.Empty;
            _clipWriteTime = default(DateTime);
            ScanFiles();
            Status = "reloaded";
        }

        public void Dispose()
        {
            Stop();
            if (_source != null)
            {
                UnityEngine.Object.Destroy(_source.gameObject);
                _source = null;
            }

            if (_clip != null)
            {
                UnityEngine.Object.Destroy(_clip);
                _clip = null;
            }

            _host = null;
        }

        private void ApplyMixerGroup()
        {
            if (_source == null)
            {
                return;
            }

            try
            {
                SoundManager manager = SoundManager.i;
                if (manager == null)
                {
                    return;
                }

                FieldInfo field = typeof(SoundManager).GetField(
                    "interfaceSource",
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);
                AudioSource interfaceSource = field != null
                    ? field.GetValue(manager) as AudioSource
                    : null;
                if (interfaceSource != null &&
                    interfaceSource.outputAudioMixerGroup != null)
                {
                    _source.outputAudioMixerGroup =
                        interfaceSource.outputAudioMixerGroup;
                    MixerGroupName =
                        interfaceSource.outputAudioMixerGroup.name;
                }
            }
            catch
            {
                MixerGroupName = "none";
            }
        }
    }
}
