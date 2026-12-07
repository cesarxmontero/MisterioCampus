using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

// Una frase del informe, por ejemplo "Ari estaba en [la biblioteca] [estudiando]"
// En los desplegables salen todas las opciones del caso
public class ReportRow : MonoBehaviour
{
    const string QuestionColor = "#7A6E62";

    [SerializeField] TMP_Text sentence;
    [SerializeField] TMP_Dropdown placeDropdown;
    [SerializeField] TMP_Dropdown activityDropdown;

    // La opción 0 es la pregunta, así que la 1 es el lugar 0 del caso. Si todavía no ha elegido nada sale -1
    public int Place => placeDropdown.value - 1;
    public int Activity => activityDropdown.value - 1;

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
}