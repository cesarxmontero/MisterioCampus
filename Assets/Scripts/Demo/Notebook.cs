using System.Collections.Generic;
using Misterio.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// La libreta del jugador. A la izquierda salen las pistas o el informe, según la pestaña, y a la derecha la hoja para tachar
// Pulsando un lugar o una actividad de la hoja se tacha, y pulsándolo otra vez se destacha
public class Notebook : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] TMP_Text cluesText;
    [SerializeField] TMP_Text gridText;

    [Header("Pestañas")]
    [SerializeField] Image cluesTab;
    [SerializeField] Image reportTab;

    [Header("Informe")]
    [SerializeField] GameObject reportPage;
    [SerializeField] ReportRow[] rows;    
    [SerializeField] TMP_Text reportText; 

    // Colores
    const string HeaderColor = "#6B4FA0";  // morado, para los títulos
    const string SourceColor = "#6F6582";  // gris oscuro, para quién dio cada pista
    const string SureColor = "#C2571A";    // naranja, lo único que le queda a alguien
    const string CrossedColor = "#9A90A8"; // gris claro, tachado
    static readonly Color OpenTabColor = new Color32(243, 233, 218, 255);   // #F3E9DA
    static readonly Color ClosedTabColor = new Color32(217, 205, 190, 255); // #D9CDBE

    CaseDefinition currentCase;
    string title; // por ejemplo "Caso 48213, Normal"
    List<int> found;
    List<string> sources;
    List<Confrontation> warned; // lo que el jugador ya sabe que se guardan los sospechosos
    bool[,] crossedPlace;    // [sospechoso, lugar]
    bool[,] crossedActivity; // [sospechoso, actividad]
    Report report;
    bool showReport; // si a la izquierda sale el informe en vez de las pistas
    string problem;  // por qué no se ha podido presentar el informe

    public Report Report => report;

    void Awake()
    {
        // cada vez que se cambia un desplegable se apunta en el informe
        foreach (ReportRow row in rows)
            row.AddListener(ReportChanged);
    }

    // Deja la libreta en blanco para este caso. foundClues, foundSources y warnedClues son las listas que va llenando el juego
    public void Setup(CaseDefinition c, List<int> foundClues, List<string> foundSources, List<Confrontation> warnedClues, string caseTitle)
    {
        currentCase = c;
        title = caseTitle;
        found = foundClues;
        sources = foundSources;
        warned = warnedClues;
        crossedPlace = new bool[c.Suspects.Count, c.Places.Count];
        crossedActivity = new bool[c.Suspects.Count, c.Activities.Count];
        report = new Report(c.Suspects.Count);
        showReport = false;
        problem = null;

        // una frase por sospechoso, las que sobran se esconden
        for (int s = 0; s < rows.Length; s++)
        {
            rows[s].gameObject.SetActive(s < c.Suspects.Count);
            if (s < c.Suspects.Count)
                rows[s].Setup(c.Suspects[s], c.Places, c.Activities);
        }
    }

    public void Refresh()
    {
        cluesText.gameObject.SetActive(!showReport);
        reportPage.SetActive(showReport);
        PaintTab(cluesTab, "Pistas", !showReport);
        PaintTab(reportTab, "Informe", showReport);
        if (showReport)
            WriteReport();
        else
            WriteClues();
        WriteGrid();
    }

    // Los botones de las pestañas
    public void ShowCluesTab()
    {
        showReport = false;
        Refresh();
    }

    public void ShowReportTab()
    {
        showReport = true;
        Refresh();
    }

    // Enseña el informe con lo que falta o no cuadra
    public void ShowProblem(string text)
    {
        showReport = true;
        problem = text;
        Refresh();
    }

    // Unity lo llama al hacer clic en la libreta. Si se ha pulsado un nombre de la hoja se tacha o se destacha
    public void OnPointerClick(PointerEventData eventData)
    {
        int link = TMP_TextUtilities.FindIntersectingLink(gridText, eventData.position, null);
        if (link == -1)
            return;
        Toggle(gridText.textInfo.linkInfo[link].GetLinkID());
        Refresh();
    }

    // El id del enlace es por ejemplo "p_2_1", el lugar 1 del sospechoso 2. Las actividades empiezan por "a"
    void Toggle(string id)
    {
        string[] parts = id.Split('_');
        int suspect = int.Parse(parts[1]);
        int value = int.Parse(parts[2]);
        if (parts[0] == "p")
            crossedPlace[suspect, value] = !crossedPlace[suspect, value];
        else
            crossedActivity[suspect, value] = !crossedActivity[suspect, value];
    }

    // Apunta en el informe lo que hay en los desplegables. El aviso que hubiera ya no vale
    void ReportChanged()
    {
        for (int s = 0; s < currentCase.Suspects.Count; s++)
        {
            report.PlaceOf[s] = rows[s].Place;
            report.ActivityOf[s] = rows[s].Activity;
        }
        problem = null;
        Refresh();
    }

    // La pestaña abierta va en morado y la otra en gris
    static void PaintTab(Image tab, string name, bool open)
    {
        TMP_Text label = tab.GetComponentInChildren<TMP_Text>();
        if (open)
        {
            tab.color = OpenTabColor;
            label.text = "<color=" + HeaderColor + "><b>" + name + "</b></color>";
        }
        else
        {
            tab.color = ClosedTabColor;
            label.text = "<color=" + SourceColor + ">" + name + "</color>";
        }
    }

    // Cada pista sale con quién o qué la dio delante, como en los diálogos
    void WriteClues()
    {
        string text = "<color=" + HeaderColor + "><b>" + title + "</b></color>  <size=80%>" + found.Count + " de " + currentCase.Clues.Count + " pistas</size>\n";
        text += "<size=85%><i>Quien estaba en la biblioteca a las 23:00 robó el libro. Cada uno estaba en un sitio distinto y haciendo algo distinto.</i></size>\n\n";
        if (found.Count == 0)
            text += "Todavía no has encontrado ninguna. Busca por el campus.";
        for (int i = 0; i < found.Count; i++)
        {
            text += (i + 1) + ". <color=" + SourceColor + "><b>" + sources[i] + "</b></color>   "
                + currentCase.Clues[found[i]].GetText(currentCase) + "\n";
        }
        cluesText.text = text;
    }

    // El culpable no se elige, es quien esté en la biblioteca
    void WriteReport()
    {
        string text;
        int culprit = report.Culprit(currentCase);
        if (culprit == -1)
            text = "Quien esté en " + currentCase.Places[currentCase.CrimePlace] + " es quien robó el libro.";
        else
            text = "Así que quien robó el libro fue <b>" + currentCase.Suspects[culprit] + "</b>.";

        // quién se guarda algo y qué hay que demostrarle
        foreach (Confrontation confrontation in warned)
        {
            if (!found.Contains(confrontation.Clue))
                text += "\n<size=80%><b>" + currentCase.Suspects[confrontation.Suspect] + "</b> se guarda algo. Te lo dirá si le dices "
                    + confrontation.Question(currentCase) + ".</size>";
        }

        if (problem != null)
            text += "\n\n<color=" + SureColor + "><b>" + problem + "</b></color>";
        else
            text += "\n\n<size=80%>Cuando lo tengas, pulsa Presentar el informe.</size>";
        reportText.text = text;
    }

    // alineamos los nombres
    void WriteGrid()
    {
        string text = "<color=" + HeaderColor + "><b>Hoja de deducción</b></color>  <size=80%>pulsa para tachar</size>\n";
        for (int s = 0; s < currentCase.Suspects.Count; s++)
        {
            text += "\n<b>" + currentCase.Suspects[s] + "</b><pos=120>" + ValuesLine(s, "p", currentCase.Places, crossedPlace) + "\n";
            text += "<pos=120>" + ValuesLine(s, "a", currentCase.Activities, crossedActivity) + "\n";
        }
        gridText.text = text;
    }

    // Una línea de la hoja. Cada nombre va dentro de un enlace para poder pulsarlo
    // Si a un sospechoso solo le queda uno sin tachar, sale en naranja porque ya es seguro
    static string ValuesLine(int suspect, string kind, List<string> names, bool[,] crossed)
    {
        int left = 0;
        for (int v = 0; v < names.Count; v++)
        {
            if (!crossed[suspect, v])
                left++;
        }

        string line = "";
        for (int v = 0; v < names.Count; v++)
        {
            if (v > 0)
                line += "   ";

            string name = names[v];
            if (crossed[suspect, v])
                name = "<color=" + CrossedColor + "><s>" + name + "</s></color>";
            else if (left == 1)
                name = "<color=" + SureColor + "><b>" + name + "</b></color>";

            line += "<link=\"" + kind + "_" + suspect + "_" + v + "\">" + name + "</link>";
        }
        return line;
    }
}