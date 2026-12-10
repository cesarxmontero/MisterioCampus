using System.Collections.Generic;
using UnityEngine;

// Alguien o algo del campus que da pistas, un sospechoso o un indicio
public class ClueSpot : Interactable
{
    const float TwinkleTime = 1.6f; 
    const float TurnTime = 0.2f; 
    const float DotGap = 0.35f;  // entre lo alto del dibujo de un indicio y su brillo
    const float BreathSize = 0.012f; // lo que se estira hacia arriba al coger aire
    const float HopTime = 0.25f;     // saltito al girarse hacia ti
    const float HopHeight = 0.12f;
    const float TalkBob = 0.04f;     // lo que bota mientras le salen las letras

    string source; // quién da las pistas (sospechoso o indicio)
    [SerializeField] Transform dot; 
    [SerializeField] float pitch = 1f; // el tono la voz
    Vector3 dotSize; // tamaño del brillo
    float facing = 1f; // 1 izquierda -1 derecha
    Transform body;
    Vector3 bodyPosition;
    Vector3 bodyScale;
    float breathTime;   // para que respiren diferente
    float breathOffset;
    float hopAt = -1f;
    SpeechBubble voice;

    // Solo en los indicios. Cada hueco es de un tipo de pista, en orden lugar, actividad, relación, lugar etc
    // 0 lugar, 1 actividad, 2 relación, 3 lugar, 4 actividad, 5 relación, 6 lugar
    [SerializeField] GameObject[] drawings;
    [SerializeField] string[] names;

    List<int> clues = new List<int>();

    public string Source => source;
    public float Pitch => pitch;
    public List<int> Clues => clues;
    public bool IsEvidence => drawings.Length > 0;
    public override string Verb => IsEvidence ? "Mirar" : "Hablar";

    void Awake()
    {
        dotSize = dot.localScale;
        body = transform.Find("Cuerpo"); // los indicios no tienen
        if (body != null)
        {
            bodyPosition = body.localPosition;
            bodyScale = body.localScale;
        }
        breathTime = Random.Range(2.6f, 3.8f);
        breathOffset = Random.Range(0f, breathTime);
    }

    // animacion brillito
    void Update()
    {
        float t = (1f - Mathf.Cos(Time.time * Mathf.PI / TwinkleTime)) / 2f;
        dot.localScale = dotSize * Mathf.Lerp(0.8f, 1.1f, t);
        dot.localRotation = Quaternion.Euler(0f, 0f, 18f * t);

        // pequeña animacion
        if (IsEvidence)
            return;
        Vector3 size = transform.localScale;
        size.x = Mathf.MoveTowards(size.x, facing, 2f / TurnTime * Time.deltaTime);
        transform.localScale = size;

        // respira, salta al girarse y bota al hablar
        if (body == null)
            return;
        float breath = 1f + BreathSize * Mathf.Sin((Time.time + breathOffset) * 2f * Mathf.PI / breathTime);
        float lift = 0f;
        if (Time.time - hopAt < HopTime)
            lift = Mathf.Sin((Time.time - hopAt) / HopTime * Mathf.PI) * HopHeight;
        if (voice != null && voice.Typing)
            lift += Mathf.Abs(Mathf.Sin(Time.time * 12f)) * TalkBob;
        body.localScale = new Vector3(bodyScale.x, bodyScale.y * breath, bodyScale.z);
        body.localPosition = bodyPosition + new Vector3(0f, lift, 0f);
    }

    // El nombre de un sospechoso
    public void SetName(string name)
    {
        source = name;
    }

    // Las pistas de un sospechoso
    public void SetClues(List<int> newClues)
    {
        clues = newClues;
    }

    public void Face(float x, bool now)
    {
        facing = x < transform.position.x ? 1f : -1f;
        if (now)
            transform.localScale = new Vector3(facing, 1f, 1f);
        else
            hopAt = Time.time; // saltito al girarse hacia quien le habla
    }

    // Animacion mientras habla
    public void Speak(SpeechBubble bubble)
    {
        voice = bubble;
    }

    // La pista de un indicio con el dibujo que le toca
    public void SetEvidence(int clue, int shown)
    {
        clues = new List<int> { clue };
        source = names[shown];
        // primero se apagan todos y luego se enciende el suyo porque un dibujo puede estar en varios huecos
        foreach (GameObject piece in drawings)
        {
            if (piece != null)
                piece.SetActive(false);
        }
        drawings[shown].SetActive(true);

        Transform drawing = drawings[shown].transform;
        Transform mark = drawing.Find("Brillo");
        if (mark != null)
        {
            dot.position = mark.position;
            return;
        }

        // lo alto del dibujo sale de su sprite que vale aunque la sala esté apagada
        float top = drawing.localPosition.y + drawing.GetComponent<SpriteRenderer>().sprite.bounds.max.y * drawing.localScale.y;
        dot.localPosition = new Vector3(0f, top + DotGap, 0f);
    }

    // Los dibujos de los indicios de una sala elegidos a la vez para que se repitan lo menos posible
    public static int[] PickDrawings(List<ClueSpot> spots, List<int> kinds, System.Random random)
    {
        List<int>[] options = new List<int>[spots.Count]; // los huecos de su tipo con dibujo
        for (int s = 0; s < spots.Count; s++)
        {
            options[s] = new List<int>();
            for (int i = kinds[s]; i < spots[s].drawings.Length; i += 3)
            {
                if (spots[s].drawings[i] != null)
                    options[s].Add(i);
            }
        }

        List<int[]> best = new List<int[]>();
        int fewest = int.MaxValue;
        int[] pick = new int[spots.Count]; // la opción de cada indicio en esta vuelta
        while (true)
        {
            int[] combo = new int[spots.Count];
            HashSet<string> seen = new HashSet<string>(); // los dibujos distintos que salen
            for (int s = 0; s < spots.Count; s++)
            {
                combo[s] = options[s][pick[s]];
                seen.Add(spots[s].drawings[combo[s]].name);
            }
            int repeats = spots.Count - seen.Count;
            if (repeats < fewest)
            {
                fewest = repeats;
                best.Clear();
            }
            if (repeats == fewest)
                best.Add(combo);

            // la siguiente combinación
            int d = 0;
            while (d < spots.Count && ++pick[d] == options[d].Count)
            {
                pick[d] = 0;
                d++;
            }
            if (d == spots.Count)
                break;
        }
        return best[random.Next(best.Count)];
    }

    public void MarkFound(bool found)
    {
        dot.gameObject.SetActive(!found);
    }
}