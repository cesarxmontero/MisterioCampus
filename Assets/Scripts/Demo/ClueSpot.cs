using System.Collections.Generic;
using UnityEngine;

// Alguien o algo del campus que da pistas, un sospechoso o un indicio
public class ClueSpot : Interactable
{
    const float TwinkleTime = 1.6f; 

    string source; // quién da las pistas (sospechoso o indicio)
    [SerializeField] Transform dot; 
    Vector3 dotSize; // tamaño del brillo

    // Solo en los indicios. Un dibujo y un nombre por cada tipo de pista, en el orden lugar, actividad y relación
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

    // La pista de un indicio. Enseña el dibujo de su tipo y se pone su nombre
    public void SetEvidence(int clue, int kind)
    {
        clues = new List<int> { clue };
        source = names[kind];
        for (int i = 0; i < drawings.Length; i++)
            drawings[i].SetActive(i == kind);
    }

    public void MarkFound(bool found)
    {
        dot.gameObject.SetActive(!found);
    }
}