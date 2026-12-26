using System;
using UnityEngine;

// Plays every sound effect and the day/night music.
// Other scripts call it like this:  GameAudio.Play(a => a.chop);
public class GameAudio : MonoBehaviour
{
    [Serializable]
    public class Sound
    {
        public AudioClip[] clips;                        // one is picked at random
        [Range(0f, 1f)] public float volume = 1f;
        [Range(0f, 0.3f)] public float pitchChange = 0.06f;   // so repeated sounds are not identical
        [NonSerialized] public float lastPlayed = -1f;
    }

    [Header("Day")]
    public Sound step;
    public Sound chop;
    public Sound treeFall;
    public Sound pick;
    public Sound goldBreak;
    public Sound knife;
    public Sound sheepHit;
    public Sound sheepDie;

    [Header("Night")]
    public Sound sword;
    public Sound hitThud;             // the weight under every hit of an ability
    public Sound hitBronze;           // one for each sword, see Gear.HitSound
    public Sound hitIron;
    public Sound hitKnight;
    public Sound hitGuard;
    public Sound shield;
    public Sound playerHurt;
    public Sound heartbeat;
    public Sound skullSwing;
    public Sound skullHit;
    public Sound skullDie;
    public Sound bowShot;
    public Sound boneThrow;
    public Sound minotaurGrowl;
    public Sound hammerSlam;

    [Header("Menu and Phases")]
    public Sound buttonClick;
    public Sound heal;
    public Sound menuOpen;
    public Sound nightStart;
    public Sound dayStart;
    public Sound gameOver;

    [Header("Music")]
    [SerializeField] private DayNightCycle cycle;           // empty in the main menu: only the day music plays
    [SerializeField] private AudioClip dayMusic;
    [SerializeField] private AudioClip nightMusic;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.33f;
    [SerializeField, Range(0f, 1f)] private float menuMusicVolume = 0.17f;   // quieter at the dusk camp and the sunrise screen
    [SerializeField] private float fadeTime = 2f;

    private const int SourceCount = 12;          // sounds that can play at the same time
    private const float MinRepeatTime = 0.04f;   // the same sound twice at once would just be loud

    private static GameAudio instance;

    private AudioSource[] sources;
    private int nextSource;
    private AudioSource daySource;
    private AudioSource nightSource;
    private bool musicStopped;

    void Awake()
    {
        instance = this;
        sources = new AudioSource[SourceCount];
        for (int i = 0; i < SourceCount; i++) sources[i] = AddSource(null);

        daySource = AddSource(dayMusic);
        nightSource = AddSource(nightMusic);
    }

    AudioSource AddSource(AudioClip music)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.clip = music;
        source.loop = music != null;
        source.volume = 0f;
        return source;
    }

    void OnEnable()
    {
        if (cycle == null) return;
        cycle.DayEnded += OnDayEnded;
        cycle.NightStarted += OnNightStarted;
    }

    void OnDisable()
    {
        if (cycle == null) return;
        cycle.DayEnded -= OnDayEnded;
        cycle.NightStarted -= OnNightStarted;
    }

    void OnDayEnded() => Play(a => a.menuOpen);
    void OnNightStarted() => Play(a => a.nightStart);

    public static void Play(Func<GameAudio, Sound> choose)
    {
        if (instance != null) instance.PlaySound(choose(instance));
    }

    // Fades the music out until the scene is loaded again
    public static void StopMusic()
    {
        if (instance != null) instance.musicStopped = true;
    }

    void PlaySound(Sound sound)
    {
        if (sound.clips == null || sound.clips.Length == 0) return;
        if (Time.unscaledTime - sound.lastPlayed < MinRepeatTime) return;
        sound.lastPlayed = Time.unscaledTime;

        AudioSource source = sources[nextSource];
        nextSource = (nextSource + 1) % sources.Length;

        source.clip = sound.clips[UnityEngine.Random.Range(0, sound.clips.Length)];
        source.volume = sound.volume;
        source.pitch = 1f + UnityEngine.Random.Range(-sound.pitchChange, sound.pitchChange);
        source.Play();
    }

    // Fades between the day and night music (unscaled time: it also works while the game is paused)
    void Update()
    {
        bool isNight = cycle != null && cycle.IsNight && !cycle.WaitingForDay;
        bool inMenu = cycle == null || cycle.WaitingForNight || cycle.WaitingForDay;
        float day = isNight ? 0f : inMenu ? menuMusicVolume : musicVolume;
        float night = isNight ? musicVolume : 0f;
        Fade(daySource, musicStopped ? 0f : day);
        Fade(nightSource, musicStopped ? 0f : night);
    }

    void Fade(AudioSource music, float target)
    {
        if (music.clip == null) return;
        if (target > 0f && !music.isPlaying) music.Play();

        float speed = Mathf.Max(musicVolume, 0.01f) / Mathf.Max(fadeTime, 0.01f);
        music.volume = Mathf.MoveTowards(music.volume, target, speed * Time.unscaledDeltaTime);

        if (target <= 0f && music.volume <= 0f && music.isPlaying) music.Stop();
    }
}
