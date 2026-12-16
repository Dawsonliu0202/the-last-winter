using ConcreteWinter.Iso.Core;
using UnityEngine;

namespace ConcreteWinter.Iso.Presentation
{
    /// <summary>
    /// Real audio clips (CC0, curated into the project) replace the prototype's runtime
    /// beep synthesis. Loops are driven by game state; one-shots are triggered by actions.
    /// </summary>
    public sealed class IsoAudioDirector : MonoBehaviour
    {
        private IsoAssetLibrary _library;
        private IsoGameSession _session;
        private AudioSource _wind;
        private AudioSource _fire;
        private AudioSource _store;
        private AudioSource _music;
        private AudioSource _sfx;
        private AudioSource _ui;
        private float _master = 0.8f;
        private float _targetMusic = 0.55f;
        private float _targetFire;
        private float _targetStore;
        private bool _titleMode;

        public float MasterVolume
        {
            get => _master;
            set
            {
                _master = Mathf.Clamp01(value);
                AudioListener.volume = _master;
                PlayerPrefs.SetFloat("cw_master_volume", _master);
            }
        }

        public void Initialize(IsoAssetLibrary library)
        {
            _library = library;
            _master = PlayerPrefs.GetFloat("cw_master_volume", 0.8f);
            AudioListener.volume = _master;

            _wind = MakeLoop("Amb_Wind", "amb_wind_loop", 0.35f);
            _fire = MakeLoop("Amb_Fire", "amb_fire_loop", 0f);
            _store = MakeLoop("Amb_Store", "amb_store_hum", 0f);
            _music = MakeLoop("Music_Night", "music_night", 0f);
            _sfx = MakeSource("Sfx_OneShot", false);
            _ui = MakeSource("Ui_OneShot", false);
        }

        private AudioSource MakeLoop(string name, string clipKey, float volume)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = volume;
            var clip = _library.Clip(clipKey);
            if (clip != null)
            {
                src.clip = clip;
                src.Play();
            }
            return src;
        }

        private AudioSource MakeSource(string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.loop = loop;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            return src;
        }

        public void BindSession(IsoGameSession session, bool title)
        {
            _session = session;
            _titleMode = title;
            _targetMusic = title ? 0.7f : 0.34f;
            if (_library == null) return;
            var clip = _library.Clip("music_night");
            if (clip != null && _music.clip != clip)
            {
                _music.clip = clip;
                _music.Play();
            }
            var windClip = _library.Clip("amb_wind_loop");
            if (windClip != null && _wind.clip != windClip)
            {
                _wind.clip = windClip;
                _wind.Play();
            }
            var storeClip = _library.Clip("amb_store_hum");
            if (storeClip != null && _store.clip != storeClip)
            {
                _store.clip = storeClip;
                _store.Play();
            }
            var fireClip = _library.Clip("amb_fire_loop");
            if (fireClip != null && _fire.clip != fireClip)
            {
                _fire.clip = fireClip;
                _fire.Play();
            }
        }

        public void Tick(float dt, bool paused)
        {
            if (_session == null || _library == null) return;

            float nearestFire = 999f;
            var entities = _session.World.Entities;
            for (int i = 0; i < entities.Count; i++)
            {
                var e = entities[i];
                if (e.Removed || e.Stove == null || !e.Stove.IsLit) continue;
                float d = Vector2.Distance(new Vector2(_session.PlayerGridX, _session.PlayerGridY), new Vector2(e.X, e.Y));
                if (d < nearestFire) nearestFire = d;
            }
            _targetFire = nearestFire < 7f ? Mathf.Clamp01(1f - nearestFire / 7f) * 0.7f : 0f;

            var building = _session.World.GetBuildingAt(_session.PlayerGridX, _session.PlayerGridY);
            _targetStore = building != null && building.Id == "store" ? 0.35f : 0f;

            float duck = paused ? 0.45f : 1f;
            _wind.volume = Mathf.Lerp(_wind.volume, (_titleMode ? 0.42f : 0.32f) * duck, dt * 1.5f);
            _music.volume = Mathf.Lerp(_music.volume, _targetMusic * duck, dt * 1.2f);
            _fire.volume = Mathf.Lerp(_fire.volume, _targetFire * _master, dt * 4f);
            _store.volume = Mathf.Lerp(_store.volume, _targetStore * _master, dt * 3f);

            if (!_music.isPlaying && _music.clip != null) _music.Play();
            if (!_wind.isPlaying && _wind.clip != null) _wind.Play();
            if (!_fire.isPlaying && _fire.clip != null) _fire.Play();
            if (!_store.isPlaying && _store.clip != null) _store.Play();
        }

        public void PlaySfx(string key)
        {
            if (_library == null || string.IsNullOrEmpty(key)) return;
            var clip = ResolveClip(key);
            if (clip != null && _sfx != null) _sfx.PlayOneShot(clip, 0.9f);
        }

        public void PlayUi(string key)
        {
            if (_library == null || string.IsNullOrEmpty(key)) return;
            var clip = ResolveClip(key);
            if (clip != null && _ui != null) _ui.PlayOneShot(clip, 0.65f);
        }

        public void PlayFootstep(IsoTileKind kind)
        {
            string prefix = kind == IsoTileKind.HomeFloor || kind == IsoTileKind.StoreFloor ? "foot_wood_" :
                (kind == IsoTileKind.UnderConcrete || kind == IsoTileKind.Sidewalk || kind == IsoTileKind.StoreFloor ? "foot_concrete_" : "foot_snow_");
            // Store floors are linoleum; concrete is the closest authored surface.
            if (kind == IsoTileKind.StoreFloor) prefix = "foot_concrete_";
            if (kind == IsoTileKind.HomeFloor) prefix = "foot_wood_";
            int i = UnityEngine.Random.Range(1, 5);
            PlaySfx(prefix + i);
        }

        private AudioClip ResolveClip(string key)
        {
            if (_library.HasClip(key)) return _library.Clip(key);
            switch (key)
            {
                case "cloth": return _library.Clip("search_cloth_1");
                case "search_cloth": return _library.Clip("search_cloth_" + UnityEngine.Random.Range(1, 4));
                case "fire_ignite": return _library.Clip("fire_ignite") ?? _library.Clip("ui_confirm");
                case "fire_out": return _library.Clip("fire_out") ?? _library.Clip("ui_close");
                case "cook": return _library.Clip("cook") ?? _library.Clip("ui_confirm");
                default: return null;
            }
        }
    }
}
