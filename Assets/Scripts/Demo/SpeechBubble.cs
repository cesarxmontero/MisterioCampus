using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Burbuja de diálogo que sale encima de quien habla
public class SpeechBubble : MonoBehaviour
{
    const float MaxWidth = 460f;        // ancho máximo del texto
    const float LettersPerSecond = 45f;
    const float PopTime = 0.15f;        // lo que tarda en aparecer 
    const float Gap = 18f;              // espacio entre la cabeza y la burbuja
    const float Corner = 30f;
    const float Margin = 16f;
    const float NextSpace = 20f;        // hueco a la derecha del texto para la E 
    const string MarkColor = "#24418F";
    // etiqueta para el nombre
    const float TagHeight = 38f;        
    const float TagPadding = 16f;
    const float TagInset = 14f;
    const float TagOverlap = 10f;
    const float TagTilt = 0f;  // por si quiero torcerlo pero no me gusta

    [SerializeField] TMP_Text text;      
    [SerializeField] RectTransform tail; // el pico
    [SerializeField] GameObject next;    // la E 
    [SerializeField] RectTransform nameTag; // etiqueta nombre
    [SerializeField] TMP_Text nameText;
    [SerializeField] float pitch = 1f;   // tono las voces

    float rightPadding;  // el margen derecho del texto que hay puesto en la escena

    Vector3 head;  // el punto del campus encima del que sale
    int side;      // hacia dónde se abre
    float shownAt; // cuándo apareció
    Rect area;     // dónde ha quedado en la pantalla
    int chosen;
    bool typing;

    public int Chosen => chosen; // la opción elegida en Choose
    public bool Typing => typing; // mientras van saliendo las letras
    public bool Paused; // con la libreta abierta no se elige nada

    RectTransform Box => (RectTransform)transform;

    void Awake()
    {
        rightPadding = -text.rectTransform.offsetMax.x;
        tail.GetComponent<Image>().color = GetComponent<Image>().color; // el pico del mismo color que la burbuja
    }

    public void Show(Vector3 newHead, int newSide, string message, bool roomForNext = false)
    {
        head = newHead;
        side = newSide;
        if (!gameObject.activeSelf)
            shownAt = Time.time; 
        gameObject.SetActive(true);
        next.SetActive(false);
        Vector2 offset = text.rectTransform.offsetMax;
        offset.x = -rightPadding;
        if (roomForNext)
            offset.x -= NextSpace;
        text.rectTransform.offsetMax = offset;
        text.text = message;
        text.maxVisibleCharacters = 99999;
        Fit(message);
    }

    public void Hide()
    {
        typing = false;
        gameObject.SetActive(false);
    }
    // El nombre de quien habla
    public void SetName(string name)
    {
        nameText.text = name;
    }

    // su voz
    public void SetPitch(float newPitch)
    {
        pitch = newPitch;
    }

    // Escribe el texto letra a letra. Con E o un clic sale entero de golpe
    public IEnumerator Write(Vector3 newHead, int newSide, string message, bool wait = true)
    {
        Show(newHead, newSide, message, wait);
        text.ForceMeshUpdate();
        int total = text.textInfo.characterCount;
        float letters = 0f;
        int shown = 0;
        text.maxVisibleCharacters = 0;
        typing = true;
        while (letters < total)
        {
            yield return null; // la E que abre la conversación no cuenta
            if (Pressed())
                letters = total;
            else
                letters += LettersPerSecond * Time.deltaTime;
            text.maxVisibleCharacters = (int)letters;
            // pitido con cada letra nueva
            if ((int)letters > shown && letters < total)
                Sound.Voice(pitch);
            shown = (int)letters;
        }
        typing = false;
        if (!wait)
            yield break;
        next.SetActive(true);
        do
            yield return null;
        while (!Pressed());
    }

    // Las opciones una debajo de otra
    public IEnumerator Choose(Vector3 newHead, int newSide, List<string> options)
    {
        chosen = 0;
        Show(newHead, newSide, Options(options, chosen));
        while (true)
        {
            yield return null;
            if (Paused)
                continue;
            int before = chosen;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.eKey.wasPressedThisFrame)
                {
                    Sound.Play(Sound.Effect.Click);
                    yield break;
                }
                if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame)
                    chosen = (chosen + options.Count - 1) % options.Count;
                if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
                    chosen = (chosen + 1) % options.Count;
            }
            if (chosen != before)
                Sound.Play(Sound.Effect.Select); // con el teclado

            // cada opción
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                int link = TMP_TextUtilities.FindIntersectingLink(text, mouse.position.ReadValue(), null);
                if (link != -1)
                {
                    int over = int.Parse(text.textInfo.linkInfo[link].GetLinkID());
                    if (mouse.leftButton.wasPressedThisFrame)
                    {
                        chosen = over;
                        Sound.Play(Sound.Effect.Click);
                        yield break;
                    }
                    if (mouse.delta.ReadValue() != Vector2.zero) // con el ratón quieto manda el teclado
                        chosen = over; 
                }
            }
            text.text = Options(options, chosen);
        }
    }

    // La pone encima de su punto 
    // La pone encima de su punto 
    public void Place(SpeechBubble avoid)
    {
        Camera cam = Camera.main;
        if (!gameObject.activeSelf || cam == null)
            return;

        float scale = Box.parent.lossyScale.x; // de unidades del canvas a píxeles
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
        float rise = nameTag != null ? (TagHeight - TagOverlap) * scale : 0f; // lo que sobresale la etiqueta por arriba
        left = Mathf.Clamp(left, margin, Screen.width - margin - width);
        bottom = Mathf.Min(bottom, Screen.height - margin - height - rise);
        area = new Rect(left, bottom, width, height + rise);

        // el pico apunta a la cabeza
        float tip = Mathf.Clamp(point.x - left, corner, width - corner) / scale;
        Box.pivot = new Vector2(tip / Box.rect.width, 0f);
        Box.position = new Vector3(left + tip * scale, bottom, 0f);
        tail.anchoredPosition = new Vector2(tip, 1f); 
        Box.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, (Time.time - shownAt) / PopTime);
        if (nameTag != null)
            PlaceTag();
    }

    // La etiqueta en la esquina de arriba del lado de quien habla
    void PlaceTag()
    {
        float right = side < 0 ? 1f : 0f; // el lado
        nameTag.anchorMin = new Vector2(right, 1f);
        nameTag.anchorMax = new Vector2(right, 1f);
        nameTag.pivot = new Vector2(right, 0f);
        nameTag.anchoredPosition = new Vector2(side < 0 ? -TagInset : TagInset, -TagOverlap);
        nameTag.localRotation = Quaternion.Euler(0f, 0f, side < 0 ? -TagTilt : TagTilt);
    }

    // Ajusta el tamaño al texto
    void Fit(string message)
    {
        Vector2 size = text.GetPreferredValues(message, MaxWidth - 2f, 0f);
        RectTransform inner = text.rectTransform;
        float width = Mathf.Min(size.x, MaxWidth - 2f) + 2f + inner.offsetMin.x - inner.offsetMax.x;
        float height = size.y + inner.offsetMin.y - inner.offsetMax.y;
        Box.sizeDelta = new Vector2(width, height);
        if (nameTag != null) // etiqueta
            nameTag.sizeDelta = new Vector2(nameText.GetPreferredValues(nameText.text).x + TagPadding * 2f, TagHeight);
    }

    // Una opción por línea
    static string Options(List<string> options, int marked)
    {
        string lines = "";
        for (int i = 0; i < options.Count; i++)
        {
            if (i > 0)
                lines += "\n";
            lines += "<link=\"" + i + "\">";
            if (i == marked)
                lines += "<color=" + MarkColor + "><u>" + options[i] + "</u></color>";
            else
                lines += options[i];
            lines += "</link>";
        }
        return lines;
    }

    // E o clic
    static bool Pressed()
    {
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            return true;
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
    }
}