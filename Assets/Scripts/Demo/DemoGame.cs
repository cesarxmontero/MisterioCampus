using System.Collections;
using System.Collections.Generic;
using Misterio.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// La partida. Al empezar se elige el nivel, se genera un caso nuevo y sus pistas se reparten por el campus
// El jugador anda con A y D. Con E habla con los sospechosos, mira los indicios y cruza las puertas
// Las pistas se apuntan en la libreta, que se abre con Tab, y desde ella se presenta el informe
public class DemoGame : MonoBehaviour
{
    const float FadeTime = 0.25f; // lo que tarda el fundido a negro en segundos
    const float RoomWidth = 19.2f;  // lo que mide cada sala
    const float RoomHeight = 10.8f;
    const float DoorGap = 1.5f;     // la distancia del jugador al cruzar una sala
    static readonly string[] LevelNames = { "Fácil", "Normal", "Difícil" };
    // Colores 
    const string MarkColor = "#24418F";
    const string GrayColor = "#5C5047";
    const string SureColor = "#AD3829";
    const string HandFont = "PatrickHand-Regular SDF";
    [Header("Pantallas")]
    [SerializeField] GameObject startScreen;
    [SerializeField] TMP_InputField seedInput; // para repetir un caso, en la pantalla de inicio
    [SerializeField] GameObject quitButton;    // el de cerrar que en la web no sirve
    [SerializeField] TMP_Text versionText;
    [SerializeField] GameObject creditsPanel;
    [SerializeField] GameObject hud;
    [SerializeField] GameObject notebookScreen;
    [SerializeField] GameObject endScreen;
    [SerializeField] Image fade; // la imagen negra del fundido

    [Header("Campus")]
    [SerializeField] GameObject[] places;
    [SerializeField] ClueSpot[] boys;  // modelos de chico
    [SerializeField] ClueSpot[] girls; // y de chica
    [SerializeField] Transform[] suspectSpots; // los sitios donde puede estar un sospechoso
    [SerializeField] Player player;
    [SerializeField] float interactRange = 1.3f; // a qué distancia se puede usar algo con E

    [Header("Textos del campus")]
    [SerializeField] TMP_Text placeText;
    [SerializeField] TMP_Text messageText;
    [SerializeField] Prompt prompt; // el aviso de la E
    [SerializeField] Bump notebookBump;
    
    [Header("Burbujas")]
    [SerializeField] SpeechBubble bubble;       // la de los sospechosos
    [SerializeField] SpeechBubble playerBubble; // la del jugador

    [Header("Libreta y final")]
    [SerializeField] Notebook notebook;
    [SerializeField] TMP_Text endText;
    [SerializeField] TMP_Text stampText;  // sello
    [SerializeField] Image stampFrame;    // marco
    [SerializeField] TMP_Text stepsLabel;
    [SerializeField] TMP_Text endFooter;   // las pistas y el tiempo
    [SerializeField] Image culpritPhoto;   // el dibujo del culpable en la foto
    [SerializeField] TMP_Text culpritName; // y su nombre debajo
    [SerializeField] bool showDifficulty;  // la dificultad calculada en la ficha. Se apaga para las pruebas

    CaseDefinition currentCase;
    Solution solution;
    HumanResult humanResult;
    int currentLevel;
    int currentSeed;
    List<int> found = new List<int>();         // las pistas encontradas, en el orden en que se encuentran
    List<string> sources = new List<string>(); // quién o qué dio cada una
    List<Confrontation> confrontations = new List<Confrontation>(); // las pistas que se guardan los sospechosos
    List<Confrontation> warned = new List<Confrontation>();  // las que el jugador ya sabe que se guardan
    Dictionary<Confrontation, int> failedAt = new Dictionary<Confrontation, int>(); // las falladas, con las pistas que tenía al fallar
    int failedConfrontations;
    int current;        // la sala en la que está el jugador
    bool changingPlace; // true mientras dura el fundido
    bool talking;       // true mientras dura una conversación
    bool asking;        // true mientras el jugador elige la respuesta
    Report endReport;   // el informe presentado
    bool showSteps;
    float startedAt;    // cuando empieza
    float caseTime;     // tiempo

    void Start()
    {
        quitButton.SetActive(Application.platform != RuntimePlatform.WebGLPlayer);
        versionText.text = "v" + Application.version; // la version por si acaso
        ShowStart();
    }

    void Update()
    {
        FitCamera();

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || changingPlace || (talking && !asking))
            return;

        // En la pantalla de inicio E empieza en normal, y en la final vuelve al inicio
        if (startScreen.activeSelf)
        {
            if (creditsPanel.activeSelf)
            {
                if (keyboard.eKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
                    ToggleCredits();
                return;
            }
            if (keyboard.eKey.wasPressedThisFrame)
                StartGame(1);
            return;
        }
        if (endScreen.activeSelf)
        {
            if (keyboard.eKey.wasPressedThisFrame)
                ShowStart();
            return;
        }

        // La libreta se abre y se cierra con Tab, y también se cierra con Escape
        if (keyboard.tabKey.wasPressedThisFrame)
        {
            if (notebookScreen.activeSelf)
                CloseNotebook();
            else
                OpenNotebook();
            return;
        }
        if (notebookScreen.activeSelf)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
                CloseNotebook();
            return;
        }
        if (asking)
            return; // las opciones las lleva la burbuja

        // Lo que está más cerca enseña la E, y con E se usa
        Interactable nearest = NearestInteractable();
        if (nearest == null)
            prompt.Hide();
        else
            prompt.Show(nearest);
        if (nearest == null || !keyboard.eKey.wasPressedThisFrame)
            return;

        ClueSpot spot = nearest as ClueSpot;
        if (spot != null)
            StartCoroutine(Talk(spot));
        Door door = nearest as Door;
        if (door != null)
            StartCoroutine(GoThrough(door));
    }

    // Las burbujas 
    void LateUpdate()
    {
        bubble.Place(null);
        playerBubble.Place(bubble);
    }

    // Pantalla de inicio. También es lo que hace el botón de volver a empezar

    public void ShowStart()
    {
        StopAllCoroutines(); // por si quedaba algoa medias
        talking = false;
        asking = false;
        playerBubble.Paused = false;
        changingPlace = false;
        bubble.Hide();
        playerBubble.Hide();
        startScreen.SetActive(true);
        creditsPanel.SetActive(false);
        hud.SetActive(false);
        notebookScreen.SetActive(false);
        endScreen.SetActive(false);
        player.CanMove = false;
        SetFade(0f);
        Sound.Music(false);
    }

    // El botón de créditos los abre y los cierra
    public void ToggleCredits()
    {
        Sound.Play(Sound.Effect.Page);
        creditsPanel.SetActive(!creditsPanel.activeSelf);
        Deselect();
    }

    // El botón de salir de la pantalla de inicio
    public void Quit()
    {
        Application.Quit();
    }

    // Los botones de nivel pasan 0 para fácil, 1 para normal y 2 para difícil
    public void StartGame(int level)
    {
        // La semilla que haya escrito el jugador o una al azar. Si el caso no sale o sus pistas
        // no caben en el campus se prueba con la siguiente
        int seed;
        if (!int.TryParse(seedInput.text, out seed) || seed <= 0)
            seed = Random.Range(1, 100000);
        GeneratedCase generated = null;
        CluePlacement placement = null;
        while (placement == null)
        {
            generated = CaseGenerator.Generate((Difficulty)level, seed);
            if (generated != null)
                placement = CluePlacement.Place(generated.Case, seed);
            if (placement == null)
                seed++;
        }
        currentCase = generated.Case;
        solution = generated.Solution;
        humanResult = generated.Human;
        currentLevel = level;
        currentSeed = seed;

        // algunos sospechosos pasan a guardarse un indicio
        confrontations = Confrontations.Plan(currentCase, placement, LevelSettings.For((Difficulty)level).Confrontations, seed);
        warned.Clear();
        failedAt.Clear();
        failedConfrontations = 0;

        // libreta en blanco y las pistas repartidas por el campus
        found.Clear();
        sources.Clear();
        notebook.Setup(currentCase, solution, found, sources, warned, "Caso " + seed + " · " + LevelNames[level]);
        NameSuspects();
        PlaceSuspects(seed);
        PlaceClues(placement, seed);

        startScreen.SetActive(false);
        hud.SetActive(true);

        current = currentCase.CrimePlace; // se empieza en la biblioteca, donde fue el robo
        ShowPlace();
        player.MoveTo(0f);
        player.CanMove = true;
        Deselect();
        messageText.text = "A y D para andar, E para usar y Tab para la libreta.";
        startedAt = Time.time;
        Sound.Play(Sound.Effect.Click);
        Sound.Music(true);
    }

    // Campus

    // Cada sospechoso del caso va a un modelo y el que sobra se queda sin nombre y PlaceClues lo esconde
    void NameSuspects()
    {
        foreach (ClueSpot spot in boys)
            spot.SetName("");
        foreach (ClueSpot spot in girls)
            spot.SetName("");

        int boy = 0;
        int girl = 0;
        foreach (string name in currentCase.Suspects)
        {
            if (CaseGenerator.IsGirl(name))
            {
                girls[girl].SetName(name);
                girl++;
            }
            else
            {
                boys[boy].SetName(name);
                boy++;
            }
        }
    }

    // Pone cada modelo en un sitio al azar
    void PlaceSuspects(int seed)
    {
        System.Random random = new System.Random(seed);
        List<Transform> free = new List<Transform>(suspectSpots);
        List<ClueSpot> models = new List<ClueSpot>(boys);
        models.AddRange(girls);
        foreach (ClueSpot model in models)
        {
            int i = random.Next(free.Count);
            model.transform.SetParent(free[i].parent);
            model.transform.position = free[i].position;
            model.Face(0f, true);
            free.RemoveAt(i);
        }
    }

    // Da a cada sospechoso sus pistas y pone los indicios en los huecos de cada sala. Lo que sobra se esconde
    // Cada indicio lleva un dibujo de su tipo al azar con la semilla, sin repetir en la sala si se puede
    // El true es para que también encuentre los de las salas apagadas
    void PlaceClues(CluePlacement placement, int seed)
    {
        System.Random random = new System.Random(seed);
        for (int r = 0; r < places.Length; r++)
        {
            int slot = 0;
            List<ClueSpot> evidence = new List<ClueSpot>();
            List<int> clues = new List<int>();
            List<int> kinds = new List<int>();
            foreach (ClueSpot spot in places[r].GetComponentsInChildren<ClueSpot>(true))
            {
                if (spot.IsEvidence)
                {
                    int clue = slot < CluePlacement.SlotsPerRoom ? placement.BySlot[r, slot] : -1;
                    slot++;
                    spot.gameObject.SetActive(clue != -1);
                    if (clue != -1)
                    {
                        evidence.Add(spot);
                        clues.Add(clue);
                        kinds.Add((int)CluePlacement.KindOf(currentCase.Clues[clue]));
                    }
                }
                else
                {
                    int suspect = currentCase.Suspects.IndexOf(spot.Source);
                    spot.gameObject.SetActive(suspect != -1);
                    if (suspect != -1)
                        spot.SetClues(placement.BySuspect[suspect]);
                }
                spot.MarkFound(false);
            }

            // los dibujos al final, los de toda la sala a la vez
            int[] shown = ClueSpot.PickDrawings(evidence, kinds, random);
            for (int i = 0; i < evidence.Count; i++)
                evidence[i].SetEvidence(clues[i], shown[i]);
        }
    }

    void ShowPlace()
    {
        for (int i = 0; i < places.Length; i++)
            places[i].SetActive(i == current);

        placeText.text = Capitalize(currentCase.Places[current]);

        // ninguna E encendida al entrar, la que toque se enciende cuando el jugador se acerque
        prompt.Hide();

        // cuántas pistas de esta sala faltan por apuntar
        int missing = 0;
        foreach (ClueSpot spot in places[current].GetComponentsInChildren<ClueSpot>())
        {
            foreach (int clue in spot.Clues)
            {
                if (!found.Contains(clue))
                    missing++;
            }
        }
        if (missing == 0)
            messageText.text = "En esta sala ya no queda nada nuevo.";
        else
            messageText.text = "Busca los brillos y pulsa E.";
    }

    // Lo más cercano al jugador en esta sala con lo que se puede hacer algo, o null si no hay nada a tiro
    Interactable NearestInteractable()
    {
        Interactable nearest = null;
        float best = interactRange;
        foreach (Interactable thing in places[current].GetComponentsInChildren<Interactable>())
        {
            float distance = Mathf.Abs(thing.transform.position.x - player.transform.position.x);
            if (distance <= best)
            {
                nearest = thing;
                best = distance;
            }
        }
        return nearest;
    }

    // Habla con un sospechoso o mira un indicio
    IEnumerator Talk(ClueSpot spot)
    {
        talking = true;
        spot.MarkFound(true);
        player.CanMove = false;
        prompt.Hide();
        // el jugador mira hacia lo que usa y los sospechosos se giran hacia él
        player.Face(spot.transform.position.x);
        if (!spot.IsEvidence)
        {
            spot.Face(player.transform.position.x, false);
            bubble.SetName(spot.Source); // nombre en la burbuja
            bubble.SetPitch(spot.Pitch); // y su voz
            spot.Speak(bubble);
        }
        int side = spot.transform.position.x < player.transform.position.x ? -1 : 1;

        int clue = NextClue(spot);
        Confrontation kept = KeptBy(spot);
        if (spot.IsEvidence)
        {
            if (clue == -1)
            {
                clue = spot.Clues[0];
                messageText.text = "Esto ya lo tienes en la libreta.";
            }
            else
                Note(clue, spot.Source);
            yield return StartCoroutine(playerBubble.Write(player.Head, 0, "<b>" + spot.Source + "</b>\n" + ClueText(clue)));
        }
        else if (clue != -1)
        {
            Note(clue, spot.Source);
            yield return StartCoroutine(bubble.Write(spot.Head, side, SaidBy(spot, clue)));

            // si ya solo le queda la que se guarda, pregunta
            if (kept != null && NextClue(spot) == -1)
            {
                warned.Add(kept);
                yield return StartCoroutine(Ask(spot, side, kept, "Si me dices " + kept.Question(currentCase) + ", te digo algo más."));
            }
        }
        else if (kept != null && Locked(kept))
        {
            messageText.text = "Busca otra pista antes de volver.";
            yield return StartCoroutine(bubble.Write(spot.Head, side, "Ya te he dicho que no."));
        }
        else if (kept != null)
            yield return StartCoroutine(Ask(spot, side, kept, "¿Ya sabes " + kept.Question(currentCase) + "?"));
        else
        {
            messageText.text = "Esto ya lo tienes en la libreta.";
            yield return StartCoroutine(bubble.Write(spot.Head, side, SaidBy(spot, spot.Clues[spot.Clues.Count - 1])));
        }

        spot.MarkFound(NextClue(spot) == -1 && KeptBy(spot) == null);
        spot.Speak(null);
        bubble.Hide();
        playerBubble.Hide();
        player.CanMove = true;
        talking = false;
    }

    // El sospechoso pregunta y el jugador elige la respuesta
    IEnumerator Ask(ClueSpot spot, int side, Confrontation kept, string question)
    {
        yield return StartCoroutine(bubble.Write(spot.Head, side, question, false));

        // todos los lugares o todas las actividades, y al final no saberlo
        List<string> options = new List<string>();
        int count = currentCase.Places.Count;
        if (kept.Category == Category.Activity)
            count = currentCase.Activities.Count;
        for (int v = 0; v < count; v++)
            options.Add(Capitalize(ValueText(kept.Category, v)));
        options.Add("Todavía no lo sé");
        messageText.text = "W y S o el ratón para elegir, E para contestar y Tab para la libreta.";
        asking = true;
        yield return StartCoroutine(playerBubble.Choose(player.Head, -side, options));
        asking = false;

        // lo elegido se queda a la vista mientras contesta
        int chosen = playerBubble.Chosen;
        playerBubble.Show(player.Head, -side, options[chosen] + ".");
        string answer;
        if (chosen == count)
        {
            messageText.text = "Lo tienes apuntado en la libreta.";
            answer = "Pues vuelve cuando lo sepas.";
        }
        else if (chosen != kept.Value)
        {
            failedConfrontations++;
            failedAt[kept] = found.Count;
            Sound.Play(Sound.Effect.Wrong);
            messageText.text = "Respuesta equivocada.";
            answer = "Eso no es verdad.";
            if (Locked(kept))
            {
                messageText.text = "Respuesta equivocada. Busca otra pista antes de volver.";
                answer = "Eso no es verdad. Vuelve cuando sepas algo más.";
            }
        }
        else
        {
            Note(kept.Clue, spot.Source);
            answer = "Eso es. " + SaidBy(spot, kept.Clue);
        }
        yield return StartCoroutine(bubble.Write(spot.Head, side, answer));
    }

    // Apunta una pista nueva en la libreta
    void Note(int clue, string source)
    {
        found.Add(clue);
        sources.Add(source);
        messageText.text = "Pista " + found.Count + " de " + currentCase.Clues.Count + " en la libreta.";
        notebookBump.Play();
        Sound.Play(Sound.Effect.Clue);
    }

    string ClueText(int clue)
    {
        return currentCase.Clues[clue].GetText(currentCase);
    }

    // La pista como la dice quien habla
    string SaidBy(ClueSpot spot, int clue)
    {
        return currentCase.Clues[clue].GetText(currentCase, currentCase.Suspects.IndexOf(spot.Source));
    }

    // La primera pista de ese sitio que todavía no está en la libreta
    int NextClue(ClueSpot spot)
    {
        foreach (int clue in spot.Clues)
        {
            if (!found.Contains(clue) && !IsKept(clue))
                return clue;
        }
        return -1;
    }

    // Lo que se guarda ese sospechoso y todavía no ha dicho
    Confrontation KeptBy(ClueSpot spot)
    {
        foreach (Confrontation confrontation in confrontations)
        {
            if (currentCase.Suspects[confrontation.Suspect] == spot.Source && !found.Contains(confrontation.Clue))
                return confrontation;
        }
        return null;
    }

    // true si es una de las pistas que se guarda algún sospechoso
    bool IsKept(int clue)
    {
        foreach (Confrontation confrontation in confrontations)
        {
            if (confrontation.Clue == clue)
                return true;
        }
        return false;
    }

    // true si falló y no ha encontrado nada nuevo. Si ya no queda nada por encontrar no bloquea
    bool Locked(Confrontation kept)
    {
        int count;
        if (!failedAt.TryGetValue(kept, out count))
            return false;
        return found.Count == count && CluesLeft() > 0;
    }

    // Las pistas que faltan sin contar las que se guardan los sospechosos
    int CluesLeft()
    {
        int left = 0;
        for (int clue = 0; clue < currentCase.Clues.Count; clue++)
        {
            if (!found.Contains(clue) && !IsKept(clue))
                left++;
        }
        return left;
    }

    // Cruza una puerta. Funde a negro, cambia de sala y deja al jugador junto a la puerta que lleva de vuelta.
    IEnumerator GoThrough(Door door)
    {
        changingPlace = true;
        player.CanMove = false;
        Sound.Play(Sound.Effect.Door);
        for (float t = 0f; t < 1f; t += Time.deltaTime / FadeTime)
        {
            SetFade(t);
            yield return null;
        }
        SetFade(1f);

        int from = current;
        current = door.Target;
        ShowPlace();
        foreach (Door back in places[current].GetComponentsInChildren<Door>())
        {
            if (back.Target == from)
            {
                float x = back.transform.position.x;
                player.MoveTo(x < 0f ? x + DoorGap : x - DoorGap);
            }
        }

        for (float t = 1f; t > 0f; t -= Time.deltaTime / FadeTime)
        {
            SetFade(t);
            yield return null;
        }
        SetFade(0f);
        player.CanMove = true;
        changingPlace = false;
    }

    void SetFade(float alpha)
    {
        fade.color = new Color(0f, 0f, 0f, alpha);
    }

    // Libreta

    public void OpenNotebook()
    {
        if ((talking && !asking) || changingPlace)
            return; // en mitad de una conversación no se abre, solo cuando toca contestar
        playerBubble.Paused = true;
        Sound.Play(Sound.Effect.NotebookOpen);
        notebookScreen.SetActive(true);
        prompt.Hide();
        notebook.ClearProblem();
        notebook.Refresh();
        player.CanMove = false;
        Deselect();
    }

    public void CloseNotebook()
    {
        Sound.Play(Sound.Effect.NotebookClose);
        notebookScreen.SetActive(false);
        playerBubble.Paused = false;
        player.CanMove = !talking;
        Deselect();
    }

    // El botón de presentar el informe. Si falta algo o no cuadra con las reglas se avisa en la libreta
    public void PresentReport()
    {
        string problem = notebook.Report.Problem(currentCase);
        if (asking)
            problem = "Contesta primero, que estás en mitad de una conversación.";
        if (problem != null)
        {
            Sound.Play(Sound.Effect.Wrong);
            notebook.ShowProblem(problem);
            return;
        }
        ShowResolution(notebook.Report);
    }

    // La ficha del caso y los pasos del solucionador humano si pulsas el boton
    void ShowResolution(Report report)
    {
        endReport = report;
        caseTime = Time.time - startedAt;
        showSteps = false;
        WriteEnd();
        StartCoroutine(Stamp());
        notebookScreen.SetActive(false);
        hud.SetActive(false);
        endScreen.SetActive(true);
        player.CanMove = false;
        Deselect();
    }

    // El botón de los pasos
    public void ToggleSteps()
    {
        Sound.Play(Sound.Effect.Page);
        showSteps = !showSteps;
        WriteEnd();
        Deselect();
    }
    // Animacion pal final 
    IEnumerator Stamp()
    {
        Transform stamp = stampText.transform;
        stamp.localScale = Vector3.zero;
        for (float time = 0f; time < 0.5f; time += Time.deltaTime)
            yield return null;
        for (float time = 0f; time < 0.12f; time += Time.deltaTime)
        {
            stamp.localScale = Vector3.one * Mathf.Lerp(2.5f, 1f, time / 0.12f);
            yield return null;
        }
        stamp.localScale = Vector3.one;
        Sound.Play(Sound.Effect.Stamp); // suena al caer
    }
    void WriteEnd()
    {
        stampText.gameObject.SetActive(!showSteps);
        stepsLabel.text = showSteps ? "← Volver a la ficha" : "Cómo se resolvía →";
        int culprit = solution.WhoWasIn(currentCase.CrimePlace);
        ShowCulprit(currentCase.Suspects[culprit]);
        // abajo las pistas y el tiempo, la dificultad solo si la activo
        endFooter.text = found.Count + " de " + currentCase.Clues.Count + " pistas · " + Duration(caseTime);
        if (notebook.HintsUsed > 0)
            endFooter.text += " · " + notebook.HintsUsed + (notebook.HintsUsed == 1 ? " ayuda" : " ayudas");
        if (showDifficulty)
            endFooter.text += " · dificultad " + humanResult.TotalCost();
        string text = "<size=75%><color=" + GrayColor + "><b><uppercase><cspace=0.12em>Informe del caso " + currentSeed + " · " + LevelNames[currentLevel] + "</cspace></uppercase></b></color></size>\n";

        if (showSteps)
        {
            text += "<b>Cómo se resolvía</b>  <size=70%><color=" + GrayColor + ">" + humanResult.Steps.Count + " pasos</color></size>\n" + Analysis() + "<size=80%>";
            for (int i = 0; i < humanResult.Steps.Count; i++)
                text += (i + 1) + ". " + humanResult.Steps[i].Text + "\n";
            endText.text = text + "</size>";
            return;
        }

        // sello + marco
        int mistakes = endReport.Mistakes(solution);
        if (mistakes == 0)
            stampText.text = "RESUELTO";
        else if (endReport.Culprit(currentCase) != culprit)
            stampText.text = "SIN RESOLVER";
        else if (mistakes == 1)
            stampText.text = "1 ERROR";
        else
            stampText.text = mistakes + " ERRORES";
        Color ink;
        ColorUtility.TryParseHtmlString(mistakes == 0 ? MarkColor : SureColor, out ink);
        ink.a = 0.88f;
        stampText.color = ink;
        stampFrame.color = ink;

        // quien fue y una fila por sospechoso
        text += "<size=270%><b>Fue " + currentCase.Suspects[culprit] + ".</b></size>\n<line-height=62>\n";
        for (int s = 0; s < currentCase.Suspects.Count; s++)
        {
            text += "<size=33><b>" + currentCase.Suspects[s] + "</b><pos=150><font=\"" + HandFont + "\"><color=" + MarkColor + ">"
                + Answer(currentCase.Places, endReport.PlaceOf[s], solution.PlaceOf[s]) + "<pos=490>"
                + Answer(currentCase.Activities, endReport.ActivityOf[s], solution.ActivityOf[s]) + "</color></font></size>\n";
        }
        endText.text = text;
    }

    // La dificultad del caso y de dónde sale calculado pr solucionador humano
    string Analysis()
    {
        LevelSettings settings = LevelSettings.For((Difficulty)currentLevel);
        string range = "de " + settings.MinCost + " a " + settings.MaxCost;
        if ((Difficulty)currentLevel == Difficulty.Hard)
            range = "de " + settings.MinCost + " en adelante"; // el máximo de difícil es solo un tope

        // cuántas veces sale cada técnica
        List<string> names = new List<string>();
        List<int> counts = new List<int>();
        foreach (Step step in humanResult.Steps)
        {
            int i = names.IndexOf(step.TechniqueName);
            if (i == -1)
            {
                names.Add(step.TechniqueName);
                counts.Add(0);
                i = names.Count - 1;
            }
            counts[i]++;
        }
        string techniques = "";
        for (int i = 0; i < names.Count; i++)
            techniques += (i > 0 ? " · " : "") + names[i] + " " + counts[i];

        return "<size=80%><b>Dificultad " + humanResult.TotalCost() + "</b>, el nivel " + LevelNames[currentLevel].ToLower() + " va " + range + "\n"
            + techniques + "\nCadena más larga, " + humanResult.LongestChain() + " pasos</size>\n\n";
    }

    // Lo que puso el jugador. Si está mal lo corrige
    static string Answer(List<string> names, int put, int right)
    {
        if (put == right)
            return names[right];
        return "<s>" + names[put] + "</s> <color=" + SureColor + ">" + names[right] + "</color>";
    }

    // La foto del culpable con el dibujo de su modelo
    void ShowCulprit(string name)
    {
        culpritName.text = name;
        List<ClueSpot> models = new List<ClueSpot>(boys);
        models.AddRange(girls);
        foreach (ClueSpot model in models)
        {
            if (model.Source != name)
                continue;
            Sprite body = model.transform.Find("Cuerpo").GetComponent<SpriteRenderer>().sprite;
            culpritPhoto.sprite = body;
            float width = culpritPhoto.rectTransform.sizeDelta.x;
            culpritPhoto.rectTransform.sizeDelta = new Vector2(width, width * body.rect.height / body.rect.width);
        }
    }

    // se pasa a min y segundos
    static string Duration(float seconds)
    {
        int total = Mathf.RoundToInt(seconds);
        return total / 60 + " min " + total % 60 + " s";
    }

    // "en la cafetería" o "cenando"
    string ValueText(Category category, int value)
    {
        if (category == Category.Place)
            return "en " + currentCase.Places[value];
        return currentCase.Activities[value];
    }

    // "la biblioteca" pasa a "La biblioteca"
    static string Capitalize(string text)
    {
        return char.ToUpper(text[0]) + text.Substring(1);
    }

    // Quita la selección de los botones, si no A, D y Espacio pueden mover la selección o pulsarlos
    static void Deselect()
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    // Si la ventana es más estrecha que 16:9 se aleja la cámara para que la sala se vea entera de lado a lado
    static void FitCamera()
    {
        Camera cam = Camera.main;
        if (cam != null)
            cam.orthographicSize = Mathf.Max(RoomHeight / 2f, RoomWidth / 2f / cam.aspect);
    }
}