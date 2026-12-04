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
    const float TailWidth = 24f;
    const float TailHeight = 12f;
    const float Corner = 30f;
    const float Margin = 16f;
    const float NextSpace = 20f;        // hueco a la derecha del texto para la E 
    const string MarkColor = "#6B4FA0"; 

    [SerializeField] TMP_Text text;      
    [SerializeField] RectTransform tail; // el pico

    static Sprite bodySprite, tailSprite; // las dibuja el código una vez y valen para las dos burbujas

    GameObject next;     // la E 
    float rightPadding;  // el margen derecho del texto que hay puesto en la escena

    Vector3 head;  // el punto del campus encima del que sale
    int side;      // hacia dónde se abre
    float shownAt; // cuándo apareció
    Rect area;     // dónde ha quedado en la pantalla

    public int Chosen { get; private set; } // la opción elegida en Choose

    RectTransform Box => (RectTransform)transform;

    // forma por código
    void Awake()
    {
        MakeSprites();
        rightPadding = -text.rectTransform.offsetMax.x;
        next = MakeNext();
        Image body = GetComponent<Image>();
        if (body == null)
            return;
        body.sprite = bodySprite;
        body.type = Image.Type.Sliced;
        body.pixelsPerUnitMultiplier = 1f;
        if (tail == null)
            return;

        // el pico 
        Image tip = tail.GetComponent<Image>();
        if (tip != null)
        {
            tip.sprite = tailSprite;
            tip.type = Image.Type.Simple;
            tip.color = body.color;
        }
        tail.anchorMin = Vector2.zero;
        tail.anchorMax = Vector2.zero;
        tail.pivot = new Vector2(0.5f, 1f);
        tail.sizeDelta = new Vector2(TailWidth, TailHeight);
        tail.localRotation = Quaternion.identity;
        tail.localScale = Vector3.one;
    }

    // measure es el texto con el que se calcula el tamaño
    public void Show(Vector3 newHead, int newSide, string message, string measure = null, bool roomForNext = false)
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
        Fit(measure ?? message);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    // Escribe el texto letra a letra. Con E o un clic sale entero de golpe
    public IEnumerator Write(Vector3 newHead, int newSide, string message, bool wait = true)
    {
        Show(newHead, newSide, message, null, wait);
        text.ForceMeshUpdate();
        int total = text.textInfo.characterCount;
        float letters = 0f;
        text.maxVisibleCharacters = 0;
        while (letters < total)
        {
            yield return null; // la E que abre la conversación no cuenta
            if (Pressed())
                letters = total;
            else
                letters += LettersPerSecond * Time.deltaTime;
            text.maxVisibleCharacters = (int)letters;
        }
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
        Chosen = 0;
        Show(newHead, newSide, Options(options, Chosen), Options(options, -1));
        Vector2 lastMouse = MousePosition();
        while (true)
        {
            yield return null;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.eKey.wasPressedThisFrame)
                    yield break;
                if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame)
                    Chosen = (Chosen + options.Count - 1) % options.Count;
                if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
                    Chosen = (Chosen + 1) % options.Count;
            }

            // cada opción
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 position = mouse.position.ReadValue();
                int link = TMP_TextUtilities.FindIntersectingLink(text, position, null);
                if (link != -1)
                {
                    int over = int.Parse(text.textInfo.linkInfo[link].GetLinkID());
                    if (mouse.leftButton.wasPressedThisFrame)
                    {
                        Chosen = over;
                        yield break;
                    }
                    if (position != lastMouse)
                        Chosen = over; 
                }
                lastMouse = position;
            }
            text.text = Options(options, Chosen);
        }
    }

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
        left = Mathf.Clamp(left, margin, Screen.width - margin - width);
        bottom = Mathf.Min(bottom, Screen.height - margin - height);
        area = new Rect(left, bottom, width, height);

        // el pico apunta a la cabeza
        float tip = Mathf.Clamp(point.x - left, corner, width - corner) / scale;
        Box.pivot = new Vector2(tip / Box.rect.width, 0f);
        Box.position = new Vector3(left + tip * scale, bottom, 0f);
        if (tail != null)
            tail.anchoredPosition = new Vector2(tip, 1f); 
        float t = Mathf.Clamp01((Time.time - shownAt) / PopTime);
        Box.localScale = Vector3.one * (Mathf.Lerp(0.8f, 1f, t) + 0.1f * Mathf.Sin(t * Mathf.PI));
    }

    // Ajusta el tamaño al texto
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
            lines += "<link=\"" + i + "\">";
            if (i == marked || marked == -1)
                lines += "<color=" + MarkColor + "><b>> " + options[i] + "</b></color>";
            else
                lines += "<alpha=#00>> <alpha=#FF>" + options[i];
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

    static Vector2 MousePosition()
    {
        if (Mouse.current == null)
            return Vector2.zero;
        return Mouse.current.position.ReadValue();
    }

    // La E 
    GameObject MakeNext()
    {
        GameObject mark = new GameObject("Seguir", typeof(RectTransform));
        mark.transform.SetParent(transform, false);
        TextMeshProUGUI letter = mark.AddComponent<TextMeshProUGUI>();
        letter.font = text.font;
        letter.fontSize = text.fontSize * 0.75f;
        letter.fontStyle = FontStyles.Bold;
        letter.color = new Color32(0x6B, 0x4F, 0xA0, 0xFF); // MarkColor
        letter.alignment = TextAlignmentOptions.BottomRight;
        letter.raycastTarget = false;
        letter.text = "E";
        RectTransform box = (RectTransform)mark.transform;
        box.anchorMin = new Vector2(1f, 0f);
        box.anchorMax = new Vector2(1f, 0f);
        box.pivot = new Vector2(1f, 0f);
        box.sizeDelta = new Vector2(20f, 24f);
        box.anchoredPosition = new Vector2(-12f, 8f);
        mark.SetActive(false);
        return mark;
    }

    // Dibuja la burbuja
    static void MakeSprites()
    {
        if (bodySprite != null)
            return;
        const int radius = 32; // al doble, así que en pantalla son esquinas de 16
        bodySprite = Sprite.Create(Paint(80, 80, (x, y) => InRoundedBox(x, y, 80f, 80f, radius)), new Rect(0, 0, 80, 80),
            new Vector2(0.5f, 0.5f), 200f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        tailSprite = Sprite.Create(Paint(48, 24, (x, y) => y >= Mathf.Abs(x - 24f)), new Rect(0, 0, 48, 24),
            new Vector2(0.5f, 1f), 200f);
    }

    // Una textura blanca con la forma que diga inside
    static Texture2D Paint(int width, int height, System.Func<float, float, bool> inside)
    {
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        Color32[] pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int hits = 0;
                for (int i = 0; i < 4; i++)
                {
                    for (int j = 0; j < 4; j++)
                    {
                        if (inside(x + (i + 0.5f) / 4f, y + (j + 0.5f) / 4f))
                            hits++;
                    }
                }
                pixels[y * width + x] = new Color32(255, 255, 255, (byte)(hits * 255 / 16));
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }

    static bool InRoundedBox(float x, float y, float width, float height, float radius)
    {
        float dx = Mathf.Max(Mathf.Max(radius - x, x - (width - radius)), 0f);
        float dy = Mathf.Max(Mathf.Max(radius - y, y - (height - radius)), 0f);
        return dx * dx + dy * dy <= radius * radius;
    }
}