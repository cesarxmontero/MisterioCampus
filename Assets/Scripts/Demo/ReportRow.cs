using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Una frase del informe, por ejemplo "Ari estaba en [la biblioteca] [estudiando]"
// En los desplegables salen todas las opciones del caso
public class ReportRow : MonoBehaviour
{
    const string QuestionColor = "#7A6E62";

    // Colores
    static readonly Color LineColor = new Color32(42, 36, 32, 115);
    static readonly Color PenColor = new Color32(36, 65, 143, 255);     // #24418F
    static readonly Color InkColor = new Color32(42, 36, 32, 255);      // #2A2420
    static readonly Color GrayColor = new Color32(92, 80, 71, 255);     // #5C5047
    static readonly Color MarkerColor = new Color32(242, 181, 68, 115); // #F2B544
    static readonly Color ShadowColor = new Color32(0, 0, 0, 51);

    [SerializeField] TMP_Text sentence;
    [SerializeField] TMP_Dropdown placeDropdown;
    [SerializeField] TMP_Dropdown activityDropdown;

    [Header("Aspecto de los desplegables")]
    [SerializeField] Sprite line;   // la raya donde se escribe
    [SerializeField] Sprite arrow;
    [SerializeField] Sprite paper;  // el papelito de la lista
    [SerializeField] Sprite marker; // el fluorescente
    [SerializeField] Sprite tick;   // la marca de lo elegido

    // La opción 0 es la pregunta, así que la 1 es el lugar 0 del caso. Si todavía no ha elegido nada sale -1
    public int Place => placeDropdown.value - 1;
    public int Activity => activityDropdown.value - 1;

    void Awake()
    {
        Paint(placeDropdown);
        Paint(activityDropdown);
    }

    public void Setup(string suspect, List<string> places, List<string> activities)
    {
        sentence.text = "<b>" + suspect + "</b><pos=110>estaba en";
        Fill(placeDropdown, "¿dónde?", places);
        Fill(activityDropdown, "¿qué hacía?", activities);
    }

    // Para que la libreta se entere cada vez que el jugador cambia uno de los dos
    public void AddListener(UnityAction action)
    {
        placeDropdown.onValueChanged.AddListener(value => action());
        activityDropdown.onValueChanged.AddListener(value => action());
    }

    // Vacía el desplegable y pone la pregunta en gris y detrás todas las opciones
    static void Fill(TMP_Dropdown dropdown, string question, List<string> names)
    {
        List<string> options = new List<string>();
        options.Add("<color=" + QuestionColor + ">" + question + "</color>");
        options.AddRange(names);
        dropdown.ClearOptions();
        dropdown.AddOptions(options);
        dropdown.SetValueWithoutNotify(0);
    }

    // Una raya para escribir encima y la lista en un papelito (por codigo para no tener que ir uno por uno)
    void Paint(TMP_Dropdown dropdown)
    {
        Sliced(dropdown.image, line);
        ColorBlock colors = dropdown.colors;
        colors.normalColor = LineColor;
        colors.highlightedColor = PenColor;
        colors.pressedColor = PenColor;
        colors.selectedColor = LineColor; // si no se queda pintado al cerrar la lista
        dropdown.colors = colors;
        dropdown.captionText.color = PenColor;
        dropdown.captionText.fontSize = 26f;
        Image arrowImage = dropdown.transform.Find("Arrow").GetComponent<Image>();
        arrowImage.sprite = arrow;
        arrowImage.color = GrayColor;
        arrowImage.SetNativeSize();

        // la lista sale justo debajo de la raya con sombra y sitio para todas las opciones
        Sliced(dropdown.template.GetComponent<Image>(), paper);
        Shadow shadow = dropdown.template.gameObject.AddComponent<Shadow>();
        shadow.effectColor = ShadowColor;
        shadow.effectDistance = new Vector2(3f, -6f);
        dropdown.template.anchoredPosition = new Vector2(0f, -4f);
        // lo que sobra en vontent alrededor de la opción es el margen de arriba y abajo de la lista
        dropdown.template.GetComponent<ScrollRect>().content.sizeDelta = new Vector2(0f, 56f); // las opciones miden 44

        // cada opción con el fluorescente debajo del ratón y la marca en la elegida
        Toggle item = dropdown.template.GetComponentInChildren<Toggle>(true);
        Image back = (Image)item.targetGraphic;
        Sliced(back, marker);
        back.rectTransform.offsetMin = new Vector2(6f, 3f);
        back.rectTransform.offsetMax = new Vector2(-6f, -3f);
        ColorBlock itemColors = item.colors;
        itemColors.normalColor = Color.clear;
        itemColors.highlightedColor = MarkerColor;
        itemColors.pressedColor = MarkerColor;
        itemColors.selectedColor = Color.clear;
        item.colors = itemColors;
        Image check = (Image)item.graphic;
        check.sprite = tick;
        check.color = PenColor;
        check.SetNativeSize();
        dropdown.itemText.color = InkColor;
        dropdown.itemText.fontSize = 24f;
    }

    static void Sliced(Image image, Sprite sprite)
    {
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 1f;
        image.color = Color.white;
    }
}