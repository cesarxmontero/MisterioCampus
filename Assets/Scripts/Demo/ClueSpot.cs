using System.Collections.Generic;
using UnityEngine;

// Alguien o algo del campus que da pistas, un sospechoso o un indicio
public class ClueSpot : Interactable
{
    const float TwinkleTime = 1.6f; 
    const float TurnTime = 0.2f; 
    const float DotGap = 0.35f;  // entre lo alto del dibujo de un indicio y su brillo

    string source; // quién da las pistas (sospechoso o indicio)
    [SerializeField] Transform dot; 
    Vector3 dotSize; // tamaño del brillo
    float facing = 1f; // 1 izquierda -1 derecha

    // Solo en los indicios. Cada hueco es de un tipo de pista, en orden lugar, actividad, relación, lugar etc
    // 0 lugar, 1 actividad, 2 relación, 3 lugar, 4 actividad, 5 relación, 6 lugar
    [SerializeField] GameObject[] drawings;
    [SerializeField] string[] names;

    List<int> clues = new List<int>();

    public string Source => source;
    public List<int> Clues => clues;
    public bool IsEvidence => drawings.Length > 0;
    public override string Verb => IsEvidence ? "Mirar" : "Hablar";

    void Awake()
    {
        dotSize = dot.localScale;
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

    // dibujo al azar de ese tipo sin repetir en la sala si se puede y lo apunta en used
    public int PickDrawing(int kind, List<string> used, System.Random random)
    {
        List<int> mine = new List<int>(); // los huecos de ese tipo con dibujo
        for (int i = kind; i < drawings.Length; i += 3)
        {
            if (drawings[i] != null)
                mine.Add(i);
        }
        List<int> free = new List<int>();
        foreach (int i in mine)
        {
            if (!used.Contains(drawings[i].name))
                free.Add(i);
        }
        if (free.Count == 0)
            free = mine; // ya salen todos, se repite uno
        int chosen = free[random.Next(free.Count)];
        used.Add(drawings[chosen].name);
        return chosen;
    }

    public void MarkFound(bool found)
    {
        dot.gameObject.SetActive(!found);
    }
}