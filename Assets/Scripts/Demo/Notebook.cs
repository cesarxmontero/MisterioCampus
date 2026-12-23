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
    [SerializeField] GameObject hintPanel; // el papel donde sale la ayuda

    [Header("Pestañas")]
    [SerializeField] Image cluesTab;
    [SerializeField] Image reportTab;

    [Header("Informe")]
    [SerializeField] GameObject reportPage;
    [SerializeField] ReportRow[] rows;    
    [SerializeField] TMP_Text reportText; 

    // Colores
    const string HeaderColor = "#2A2420";
    const string SourceColor = "#24418F";
    const string SureColor = "#AD3829";
    const string CrossedColor = "#24418F";
    const string NoteColor = "#5C5047";
    const string TitleFont = "Alegreya-Regular SDF";
    static readonly Color OpenTabColor = new Color32(239, 228, 206, 255);   // #EFE4CE
    static readonly Color ClosedTabColor = new Color32(201, 185, 148, 255); // #C9B994

    CaseDefinition currentCase;
    Solution solution;
    string title; // por ejemplo "Caso 48213, Normal"
    List<int> found;
    List<string> sources;
    List<Confrontation> warned; // lo que el jugador ya sabe que se guardan los sospechosos
    bool[,] crossedPlace;    // [sospechoso, lugar]
    bool[,] crossedActivity; // [sospechoso, actividad]
    HashSet<int> crossedClues = new HashSet<int>(); // las pistas ya usadas
    Report report;
    bool showReport; // si a la izquierda sale el informe en vez de las pistas
    string problem;  // por qué no se ha podido presentar el informe
    string lastHint; // para no contar dos veces la misma ayuda
    int hintsUsed;

    public Report Report => report;
    public int HintsUsed => hintsUsed;

    void Awake()
    {
        // cada vez que se cambia un desplegable se apunta en el informe
        foreach (ReportRow row in rows)
            row.AddListener(ReportChanged);
    }

    // Deja la libreta en blanco para este caso. foundClues, foundSources y warnedClues son las listas que va llenando el juego
    public void Setup(CaseDefinition c, Solution caseSolution, List<int> foundClues, List<string> foundSources, List<Confrontation> warnedClues, string caseTitle)
    {
        currentCase = c;
        solution = caseSolution;
        title = caseTitle;
        found = foundClues;
        sources = foundSources;
        warned = warnedClues;
        crossedPlace = new bool[c.Suspects.Count, c.Places.Count];
        crossedActivity = new bool[c.Suspects.Count, c.Activities.Count];
        crossedClues.Clear();
        report = new Report(c.Suspects.Count);
        showReport = false;
        problem = null;
        lastHint = null;
        hintsUsed = 0;
        hintPanel.SetActive(false);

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
        if (showReport)
            Sound.Play(Sound.Effect.Page);
        showReport = false;
        Refresh();
    }

    public void ShowReportTab()
    {
        if (!showReport)
            Sound.Play(Sound.Effect.Page);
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

    // Al abrir la libreta el aviso y la ayuda de antes ya no valen
    public void ClearProblem()
    {
        problem = null;
        hintPanel.SetActive(false);
    }

    // El botón de ayuda. El solucionador sigue desde lo que hay tachado en la hoja
    public void AskHint()
    {
        Hint hint = Hint.Next(currentCase, solution, found, crossedPlace, crossedActivity);
        if (hint.Helps && hint.Text != lastHint)
        {
            hintsUsed++;
            lastHint = hint.Text;
        }
        hintPanel.SetActive(true);
        hintPanel.GetComponentInChildren<TMP_Text>().text = "<color=" + HeaderColor + ">" + hint.Text + "</color>";
        Sound.Play(Sound.Effect.Page);
    }

    // Unity lo llama al hacer clic en la libreta. Si se ha pulsado un nombre de la hoja se tacha o se destacha
    public void OnPointerClick(PointerEventData eventData)
    {
        TMP_Text page = gridText;
        int link = TMP_TextUtilities.FindIntersectingLink(gridText, eventData.position, null);
        if (link == -1 && !showReport)
        {
            page = cluesText;
            link = TMP_TextUtilities.FindIntersectingLink(cluesText, eventData.position, null);
        }
        if (link == -1)
            return;
        Toggle(page.textInfo.linkInfo[link].GetLinkID());
        Sound.Play(Sound.Effect.Pencil);
        Refresh();
    }

    // El id del enlace es por ejemplo "p_2_1", el lugar 1 del sospechoso 2. Las actividades empiezan por "a"
    void Toggle(string id)
    {
        string[] parts = id.Split('_');
        if (parts[0] == "c") // una pista
        {
            int clue = int.Parse(parts[1]);
            if (!crossedClues.Remove(clue))
                crossedClues.Add(clue);
            return;
        }
        hintPanel.SetActive(false); // la hoja ha cambiado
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
        Sound.Play(Sound.Effect.Pencil);
        problem = null;
        Refresh();
    }

    // La pestaña abierta color asi como papel y la otra más oscura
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
            label.text = name;
        }
    }

    // Cada pista sale con quién o qué la dio delante, como en los diálogos
    void WriteClues()
    {
        string text = Title(title) + "<pos=70%>" + found.Count + " de " + currentCase.Clues.Count + " pistas\n";
        text += "<font=\"" + TitleFont + "\"><size=80%><color=" + NoteColor + "><i>Quien estaba en la biblioteca a las 23:00 robó el libro. Cada uno estaba en un sitio distinto y haciendo algo distinto. Pulsa una pista para tacharla.</i></color></size></font>\n\n";
        if (found.Count == 0)
            text += "Todavía no has encontrado ninguna. Busca por el campus.";
        for (int i = 0; i < found.Count; i++)
        {
            string clue = currentCase.Clues[found[i]].GetText(currentCase);
            if (crossedClues.Contains(found[i]))
                clue = "<color=" + CrossedColor + "><s>" + clue + "</s></color>";
            text += (i + 1) + ". <color=" + SourceColor + ">" + sources[i] + ":</color> <link=\"c_" + found[i] + "\">" + clue + "</link>\n";
        }
        // quién se guarda algo y qué hay que enseñarle
        foreach (Confrontation confrontation in warned)
        {
            if (!found.Contains(confrontation.Clue))
                text += "\n<color=" + SureColor + ">* " + currentCase.Suspects[confrontation.Suspect] + " se guarda algo. Te lo dirá si le dices "
                    + confrontation.Question(currentCase) + ".</color>";
            else // ya se lo ha contestado bien
                text += "\n<color=" + SourceColor + ">* Confirmado, " + Answer(confrontation) + " a las 23:00.</color>";
        }
        cluesText.text = text;
    }

    // Lo que se le ha contestado, por ejemplo "Noelia estaba en la cafetería"
    string Answer(Confrontation confrontation)
    {
        string text = currentCase.Suspects[confrontation.Target] + " estaba ";
        if (confrontation.Category == Category.Place)
            return text + "en " + currentCase.Places[confrontation.Value];
        return text + currentCase.Activities[confrontation.Value];
    }

    static string Title(string text)
    {
        return "<font=\"" + TitleFont + "\"><b><i>" + text + "</i></b></font>";
    }

    // El culpable es quien esté en la biblioteca
    void WriteReport()
    {
        string text = "Quien estaba en " + currentCase.Places[currentCase.CrimePlace] + " es quien robó el libro.";

        if (problem != null)
            text += "\n\n<color=" + SureColor + "><b>" + problem + "</b></color>";
        else
            text += "\n\n<size=80%>Cuando lo tengas, pulsa Presentar el informe.</size>";
        reportText.text = text;
    }

    // alineamos los nombres
    void WriteGrid()
    {
        string text = Title("Hoja de deducción") + "  " + Note("pulsa para tachar") + "\n";
        for (int s = 0; s < currentCase.Suspects.Count; s++)
        {
            text += "\n<size=125%>" + currentCase.Suspects[s] + "</size><indent=120>" + ValuesLine(s, "p", currentCase.Places, crossedPlace) + "</indent><line-height=150%>\n</line-height>";
            text += Note("qué hacía") + "<indent=120>" + ValuesLine(s, "a", currentCase.Activities, crossedActivity) + "</indent>\n";
        }
        gridText.text = text;
    }

    static string Note(string text)
    {
        return "<font=\"" + TitleFont + "\"><size=75%><color=" + NoteColor + "><i>" + text + "</i></color></size></font>";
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
                line += " · ";

            string name = names[v];
            if (crossed[suspect, v])
                name = "<color=" + CrossedColor + "><s>" + name + "</s></color>";
            else if (left == 1)
                name = "<color=" + SureColor + "><u>" + name + "</u></color>"; // sin negrita, que ensancha y mueve la línea

            line += "<link=\"" + kind + "_" + suspect + "_" + v + "\">" + name + "</link>";
        }
        return line;
    }
}