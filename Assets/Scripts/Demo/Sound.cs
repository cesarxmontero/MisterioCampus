using UnityEngine;
using UnityEngine.InputSystem;

// La música y los efectos que va en un objeto de la escena y los demás lo llaman con Sound.Play
// Con M se quita o se pone todo el sonido
public class Sound : MonoBehaviour
{
    public enum Effect { Step, Door, NotebookOpen, NotebookClose, Page, Pencil, Clue, Wrong, Stamp, Select, Click }

    const float FadeTime = 1.5f;  // lo que tarda en pasar de una canción a otra
    const float VoiceGap = 0.07f; // como mucho un pitido cada tanto
    const string MutedKey = "silencio";

    [Header("Música")]
    [SerializeField] AudioClip menuMusic;
    [SerializeField] AudioClip gameMusic;
    [SerializeField] float menuVolume = 0.6f;
    [SerializeField] float gameVolume = 0.35f; // más baja para que no tape las conversaciones

    [Header("Efectos")]
    [SerializeField] AudioClip[] steps; // se van turnando
    [SerializeField] AudioClip door;
    [SerializeField] AudioClip notebookOpen;
    [SerializeField] AudioClip notebookClose;
    [SerializeField] AudioClip page;
    [SerializeField] AudioClip[] pencil;
    [SerializeField] AudioClip clue;
    [SerializeField] AudioClip wrong;
    [SerializeField] AudioClip stamp;
    [SerializeField] AudioClip select;
    [SerializeField] AudioClip click;
    [SerializeField] AudioClip voice;   // el pitido de cada letra de las burbujas
    [SerializeField] float effectsVolume = 0.8f;
    [SerializeField] float doorVolume = 0.5f; 
    [SerializeField] float stepsVolume = 0.3f;
    [SerializeField] float voiceVolume = 0.25f;

    static Sound instance;
    AudioSource[] music = new AudioSource[2]; // dos para fundir una con la otra
    int playing;     // la que se oye
    float fade = 1f; // de 0 a 1 mientras cambia
    float from;      // volumen con el que empieza a subir la nueva
    float to;
    float leaving;   // y con el que empieza a bajar la otra
    AudioSource effects;
    AudioSource footsteps; // aparte porque cambian de tono
    AudioSource voices;
    float lastVoice = -1f;
    int lastStep = -1;
    int lastPencil = -1;

    public static bool Muted => AudioListener.volume == 0f;

    void Awake()
    {
        instance = this;
        for (int i = 0; i < music.Length; i++)
        {
            music[i] = NewSource();
            music[i].loop = true;
        }
        effects = NewSource();
        footsteps = NewSource();
        voices = NewSource();
        AudioListener.volume = PlayerPrefs.GetInt(MutedKey, 0) == 1 ? 0f : 1f;
    }

    AudioSource NewSource()
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        return source;
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.mKey.wasPressedThisFrame)
            SetMuted(!Muted);

        // la nueva sube mientras la otra baja
        if (fade < 1f)
        {
            fade = Mathf.Min(1f, fade + Time.unscaledDeltaTime / FadeTime);
            music[playing].volume = Mathf.Lerp(from, to, fade);
            AudioSource other = music[1 - playing];
            other.volume = leaving * (1f - fade);
            if (fade >= 1f)
                other.Stop();
        }
    }

    public static void SetMuted(bool muted)
    {
        AudioListener.volume = muted ? 0f : 1f;
        PlayerPrefs.SetInt(MutedKey, muted ? 1 : 0);
        PlayerPrefs.Save();
    }

    // La del menú o la de jugar
    public static void Music(bool inGame)
    {
        if (instance == null)
            return;
        if (inGame)
            instance.Change(instance.gameMusic, instance.gameVolume);
        else
            instance.Change(instance.menuMusic, instance.menuVolume);
    }

    void Change(AudioClip clip, float volume)
    {
        if (music[playing].clip == clip)
            return; // ya es esa
        playing = 1 - playing;
        AudioSource now = music[playing];
        leaving = music[1 - playing].volume;
        if (now.clip != clip || !now.isPlaying)
        {
            now.clip = clip;
            now.volume = 0f;
            if (clip != null)
                now.Play();
        }
        from = now.volume; // si se estaba yendo vuelve desde donde iba
        to = volume;
        fade = 0f;
    }

    public static void Play(Effect effect)
    {
        if (instance != null)
            instance.PlayEffect(effect);
    }

    void PlayEffect(Effect effect)
    {
        if (effect == Effect.Step)
        {
            AudioClip step = Pick(steps, ref lastStep);
            if (step == null)
                return;
            footsteps.pitch = Random.Range(0.92f, 1.08f); // que no suenen todos igual
            footsteps.PlayOneShot(step, stepsVolume);
            return;
        }
        AudioClip clip = Clip(effect);
        float volume = effect == Effect.Door ? effectsVolume * doorVolume : effectsVolume;
        if (clip != null)
            effects.PlayOneShot(clip, volume);
    }

    AudioClip Clip(Effect effect)
    {
        switch (effect)
        {
            case Effect.Door: return door;
            case Effect.NotebookOpen: return notebookOpen;
            case Effect.NotebookClose: return notebookClose;
            case Effect.Page: return page;
            case Effect.Pencil: return Pick(pencil, ref lastPencil);
            case Effect.Clue: return clue;
            case Effect.Wrong: return wrong;
            case Effect.Stamp: return stamp;
            case Effect.Select: return select;
            case Effect.Click: return click;
        }
        return null;
    }

    // Uno al azar que no repita el de la última vez
    static AudioClip Pick(AudioClip[] clips, ref int last)
    {
        if (clips == null || clips.Length == 0)
            return null;
        int i = Random.Range(0, clips.Length);
        if (clips.Length > 1 && i == last)
            i = (i + 1) % clips.Length;
        last = i;
        return clips[i];
    }

    // El pitido de una letra con el tono de quien habla
    public static void Voice(float pitch)
    {
        if (instance == null || instance.voice == null || Time.unscaledTime - instance.lastVoice < VoiceGap)
            return;
        instance.lastVoice = Time.unscaledTime;
        instance.voices.pitch = pitch * Random.Range(0.96f, 1.04f);
        instance.voices.PlayOneShot(instance.voice, instance.voiceVolume);
    }
}