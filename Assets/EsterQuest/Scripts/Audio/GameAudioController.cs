using System;
using System.Collections;
using UnityEngine;

// The Bootstrap PersistentGameRoot keeps this controller across all room loads.
public sealed class GameAudioController : MonoBehaviour
{
    // Keep this order aligned with the clips array in Bootstrap.unity.
    public enum Cue
    {
        UiClick, Interaction, GentleSuccess, GentleIncorrect, GentleLevelClear,
        FootstepTile01, FootstepTile02, FootstepTile03, FootstepTile04,
        JournalPageTurn, SoftObjectPush, IngredientDrop, LiquidPour, LeverSwitch,
        EsterificationModel,
        ReactionBathWarm, PurificationConveyor, PurificationStreams,
        AspirinBathWarm, AspirinConveyor, HandoffStarter, HandoffCharge,
        HandoffReaction, HandoffJar, HandoffDiagnostic, HandoffPolished,
        JournalOpen, JournalClose
    }

    public static GameAudioController Instance { get; private set; }
    public event Action<Cue> CuePlayed;

    [SerializeField] private AudioClip m_MusicClip;
    [SerializeField] private AudioClip[] m_Clips = new AudioClip[28];
    [SerializeField] private AudioClip[] m_JournalPageVariants = new AudioClip[3];
    [SerializeField, Range(0f, 1f)] private float m_MusicVolume = 0.12f;
    [SerializeField, Range(0f, 1f)] private float m_EffectsVolume = 0.55f;
    [SerializeField] private bool m_MusicEnabled = true;
    [SerializeField] private bool m_EffectsEnabled = true;

    private AudioSource m_MusicSource;
    private AudioSource m_EffectsSource;
    private AudioSource m_ConveyorSource;
    private MonoBehaviour conveyorOwner;
    private float conveyorFade;
    private const float ConveyorGain = 0.32f;
    private readonly float[] lastPlayed = new float[28];
    private Coroutine pendingSuccess;
    private float lastLevelClearAt = -100f;
    private int footstepIndex;
    private int lastJournalPageVariant = -1;
    private static readonly float[] JournalPageGains = { 0.22f, 0.12f, 0.35f };
    private LevelProgressionManager progression;

    public float MusicVolume => m_MusicVolume;
    public float EffectsVolume => m_EffectsVolume;
    public bool MusicEnabled => m_MusicEnabled;
    public bool EffectsEnabled => m_EffectsEnabled;
    public AudioClip MusicClip => m_MusicClip;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        for (int i = 0; i < lastPlayed.Length; i++) lastPlayed[i] = -100f;
        m_MusicSource = gameObject.AddComponent<AudioSource>();
        m_MusicSource.playOnAwake = false;
        m_MusicSource.loop = true;
        m_MusicSource.spatialBlend = 0f;
        m_MusicSource.clip = m_MusicClip;
        m_EffectsSource = gameObject.AddComponent<AudioSource>();
        m_EffectsSource.playOnAwake = false;
        m_EffectsSource.spatialBlend = 0f;
        m_ConveyorSource = gameObject.AddComponent<AudioSource>();
        m_ConveyorSource.playOnAwake = false;
        m_ConveyorSource.loop = true;
        m_ConveyorSource.spatialBlend = 0f;
        m_ConveyorSource.volume = 0f;
        ApplyEffects();
        ApplyMusic();
    }

    private void Start()
    {
        progression = LevelProgressionManager.Instance;
        if (progression != null) progression.OnLevelCleared += OnLevelCleared;
    }

    private void OnDestroy()
    {
        if (progression != null) progression.OnLevelCleared -= OnLevelCleared;
        if (Instance == this) Instance = null;
    }

    private void OnLevelCleared(string _)
    {
        lastLevelClearAt = Time.unscaledTime;
        if (pendingSuccess != null)
        {
            StopCoroutine(pendingSuccess);
            pendingSuccess = null;
        }
        PlayNow(Cue.GentleLevelClear);
    }

    public void SetMusicEnabled(bool enabled) { m_MusicEnabled = enabled; ApplyMusic(); }
    public void SetEffectsEnabled(bool enabled)
    {
        m_EffectsEnabled = enabled;
        if (!enabled && pendingSuccess != null)
        {
            StopCoroutine(pendingSuccess);
            pendingSuccess = null;
        }
        ApplyEffects();
    }
    public void SetMusicVolume(float volume) { m_MusicVolume = Mathf.Clamp01(volume); ApplyMusic(); }
    public void SetEffectsVolume(float volume)
    {
        m_EffectsVolume = Mathf.Clamp01(volume);
        ApplyEffects();
    }

    private void ApplyEffects()
    {
        if (m_EffectsSource == null) return;
        if (!m_EffectsEnabled) m_EffectsSource.Stop();
        m_EffectsSource.volume = m_EffectsEnabled ? m_EffectsVolume : 0f;
        m_ConveyorSource.mute = !m_EffectsEnabled;
    }

    public void StartConveyor(MonoBehaviour owner, Cue cue)
    {
        AudioClip clip = GetClip(cue);
        if (clip == null || m_ConveyorSource == null) return;
        conveyorOwner = owner;
        if (m_ConveyorSource.clip == clip && m_ConveyorSource.isPlaying) return;
        m_ConveyorSource.clip = clip;
        conveyorFade = 0f;
        m_ConveyorSource.volume = 0f;
        m_ConveyorSource.Play();
    }

    public void StopConveyor(MonoBehaviour owner)
    {
        if (conveyorOwner == owner) conveyorOwner = null;
    }

    private void Update()
    {
        if (m_ConveyorSource == null || !m_ConveyorSource.isPlaying) return;
        float target = conveyorOwner != null ? 1f : 0f;
        conveyorFade = Mathf.MoveTowards(conveyorFade, target, Time.unscaledDeltaTime * 20f);
        m_ConveyorSource.volume = conveyorFade * m_EffectsVolume * ConveyorGain;
        if (target == 0f && conveyorFade == 0f) m_ConveyorSource.Stop();
    }

    private void ApplyMusic()
    {
        if (m_MusicSource == null) return;
        m_MusicSource.volume = m_MusicEnabled ? m_MusicVolume : 0f;
        if (m_MusicClip == null || !m_MusicEnabled)
        {
            if (m_MusicSource.isPlaying) m_MusicSource.Pause();
        }
        else if (!m_MusicSource.isPlaying)
        {
            if (m_MusicSource.timeSamples > 0) m_MusicSource.UnPause();
            else m_MusicSource.Play();
        }
    }

    public AudioClip GetClip(Cue cue)
    {
        int index = (int)cue;
        return index >= 0 && m_Clips != null && index < m_Clips.Length ? m_Clips[index] : null;
    }

    public static void PlayCue(Cue cue) => Instance?.Play(cue);
    public static void PlayFootstep()
    {
        if (Instance == null) return;
        Instance.Play((Cue)((int)Cue.FootstepTile01 + Instance.footstepIndex++ % 4));
    }

    public void Play(Cue cue)
    {
        if (cue == Cue.GentleSuccess)
        {
            if (Time.unscaledTime - lastLevelClearAt < 0.3f) return;
            if (pendingSuccess != null) StopCoroutine(pendingSuccess);
            pendingSuccess = StartCoroutine(PlaySuccessAfterClearCheck());
            return;
        }
        PlayNow(cue);
    }

    private IEnumerator PlaySuccessAfterClearCheck()
    {
        yield return new WaitForSecondsRealtime(0.14f);
        pendingSuccess = null;
        PlayNow(Cue.GentleSuccess);
    }

    private void PlayNow(Cue cue)
    {
        if (!m_EffectsEnabled || m_EffectsSource == null) return;
        int index = (int)cue;
        if (index < 0 || index >= lastPlayed.Length) return;
        AudioClip clip = GetClip(cue);
        if (clip == null) return;
        float interval = cue == Cue.SoftObjectPush ? 0.72f :
            cue >= Cue.FootstepTile01 && cue <= Cue.FootstepTile04 ? 0.17f : 0.1f;
        if (Time.unscaledTime - lastPlayed[index] < interval) return;
        lastPlayed[index] = Time.unscaledTime;
        float gain = cue >= Cue.FootstepTile01 && cue <= Cue.FootstepTile04 ? 0.42f :
            cue == Cue.SoftObjectPush ? 0.48f :
            cue == Cue.GentleLevelClear ? 0.65f : 0.72f;
        if (cue == Cue.JournalPageTurn)
        {
            gain = JournalPageGains[0];
            if (m_JournalPageVariants != null && m_JournalPageVariants.Length == 3)
            {
                int next = UnityEngine.Random.Range(0, lastJournalPageVariant < 0 ? 3 : 2);
                if (lastJournalPageVariant >= 0 && next >= lastJournalPageVariant) next++;
                lastJournalPageVariant = next;
                clip = m_JournalPageVariants[next] ?? clip;
                gain = JournalPageGains[next];
            }
        }
        else if (cue == Cue.JournalOpen) gain = 0.20f;
        else if (cue == Cue.JournalClose) gain = 0.18f;
        m_EffectsSource.PlayOneShot(clip, gain);
        CuePlayed?.Invoke(cue);
    }
}
