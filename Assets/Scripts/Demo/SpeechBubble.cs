using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Burbuja de diálogo 
public class SpeechBubble : MonoBehaviour
{
    const float MaxWidth = 460f;        // ancho máximo del texto,
    const float LettersPerSecond = 45f;
    const float PopTime = 0.15f;        // lo que tarda en aparecer con el bote
    const float Gap = 18f;              // espacio entre la cabeza y el pico
    const float Corner = 30f;           // el pico nunca se acerca más que esto a una esquina
    const float Margin = 16f;           // distancia al borde de la pantalla
    const string MarkColor = "#6B4FA0"; 

    [SerializeField] TMP_Text text;      // estirado dentro de la burbuja
    [SerializeField] RectTransform tail; // el pico
    [SerializeField] GameObject next;    // lo que sale cuando ya se puede seguir con E

    Vector3 head;  // el punto del campus encima del que sale
    int side;      // hacia dónde se abre
    float shownAt; // cuándo apareció
    Rect area;     // dónde ha quedado en la pantalla

    public int Chosen { get; private set; } // la opción elegida en chose

    RectTransform Box => (RectTransform)transform;

    void Awake()
    {
        Image body = GetComponent<Image>();
        Image tip = null;
        if (tail != null)
            tip = tail.GetComponent<Image>();
        if (body != null && tip != null)
            tip.color = body.color;
    }

    // measure es el texto con el que se calcula el tamaño
    public void Show(Vector3 newHead, int newSide, string message, string measure = null)
    {
        head = newHead;
        side = newSide;
        if (!gameObject.activeSelf)
            shownAt = Time.time; 
        gameObject.SetActive(true);
        if (next != null)
            next.SetActive(false);
        text.text = message;
        text.maxVisibleCharacters = 99999;
        Fit(measure ?? message);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    // Escribe el texto letra a letra, con E sale entero de golpe
    public IEnumerator Write(Vector3 newHead, int newSide, string message, bool wait = true)
    {
        Show(newHead, newSide, message);
        text.ForceMeshUpdate();
        int total = text.textInfo.characterCount;
        float letters = 0f;
        text.maxVisibleCharacters = 0;
        while (letters < total)
        {
            yield return null; // así la E que abrió la conversación no cuenta
            if (Pressed())
                letters = total;
            else
                letters += LettersPerSecond * Time.deltaTime;
            text.maxVisibleCharacters = (int)letters;
        }
        if (!wait)
            yield break;
        if (next != null)
            next.SetActive(true);
        do
            yield return null;
        while (!Pressed());
    }

    // Las opciones una debajo de otra. W y S o las flechas mueven la marca y con E queda elegida en cosen
    public IEnumerator Choose(Vector3 newHead, int newSide, List<string> options)
    {
        Chosen = 0;
        Show(newHead, newSide, Options(options, Chosen), Options(options, -1));
        while (true)
        {
            yield return null;
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                continue;
            if (keyboard.eKey.wasPressedThisFrame)
                yield break;
            if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame)
                Chosen = (Chosen + options.Count - 1) % options.Count;
            if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
                Chosen = (Chosen + 1) % options.Count;
            text.text = Options(options, Chosen);
        }
    }

    // La pone encima de su punto del campus abierta hacia su lado y sin salirse de la pantalla
    // Si pisa a avoid se aparta hacia el otro lado
    public void Place(SpeechBubble avoid)
    {
        Camera cam = Camera.main;
        if (!gameObject.activeSelf || cam == null)
            return;

        float scale = Box.parent.lossyScale.x; 
        Vector3 point = cam.WorldToScreenPoint(head);
        float width = Box.rect.width * scale;
        float height = Box.rect.height * scale;
        float corner = Corner * scale;

        float left = point.x - width / 2f;
        if (side > 0)
            left = point.x - corner;
        else if (side < 0)
            left = point.x + corner - width;
        float bottom = point.y + Gap * scale;

        if (avoid != null && avoid.gameObject.activeSelf && avoid.area.Overlaps(new Rect(left, bottom, width, height)))
        {
            if (point.x < avoid.area.center.x)
                left = avoid.area.xMin - Gap * scale - width;
            else
                left = avoid.area.xMax + Gap * scale;
        }

        float margin = Margin * scale;
        left = Mathf.Clamp(left, margin, Screen.width - margin - width);
        bottom = Mathf.Min(bottom, Screen.height - margin - height);
        area = new Rect(left, bottom, width, height);

        // el pico apunta a la cabeza y la burbuja crece desde él
        float tip = Mathf.Clamp(point.x - left, corner, width - corner) / scale;
        Box.pivot = new Vector2(tip / Box.rect.width, 0f);
        Box.position = new Vector3(left + tip * scale, bottom, 0f);
        if (tail != null)
            tail.anchoredPosition = new Vector2(tip, 0f);
        float t = Mathf.Clamp01((Time.time - shownAt) / PopTime);
        Box.localScale = Vector3.one * (Mathf.Lerp(0.8f, 1f, t) + 0.1f * Mathf.Sin(t * Mathf.PI));
    }

    // Ajusta el tamaño al texto mas el margen 
    // Lo de restar y sumar 2 es para que el texto no salte de línea por un redondeo
    void Fit(string measure)
    {
        Vector2 size = text.GetPreferredValues(measure, MaxWidth - 2f, 0f);
        RectTransform inner = text.rectTransform;
        float width = Mathf.Min(size.x, MaxWidth - 2f) + 2f + inner.offsetMin.x - inner.offsetMax.x;
        float height = size.y + inner.offsetMin.y - inner.offsetMax.y;
        Box.sizeDelta = new Vector2(width, height);
    }

    // Una opción por línea
    static string Options(List<string> options, int marked)
    {
        string lines = "";
        for (int i = 0; i < options.Count; i++)
        {
            if (i > 0)
                lines += "\n";
            if (i == marked || marked == -1)
                lines += "<color=" + MarkColor + "><b>> " + options[i] + "</b></color>";
            else
                lines += "<alpha=#00>> <alpha=#FF>" + options[i];
        }
        return lines;
    }

    static bool Pressed()
    {
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
    }
}