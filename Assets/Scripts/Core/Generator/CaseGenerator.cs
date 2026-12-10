using System.Collections.Generic;

namespace Misterio.Core
{
    // Generador de casos
    public static class CaseGenerator
    {
        public static readonly string[] SuspectNames = { "Josep", "Ari", "Luna", "Lucía" }; // con estos se monta el caso pero luego se cambian
        public static readonly string[] BoyNames = { "Josep", "Nil", "Yeray", "Carlos", "Victor", "Jaime", "Jordi", "Adri" };
        public static readonly string[] GirlNames = { "Ari", "Luna", "Lucía", "Belén", "Ainara", "Marta", "Itziar", "Paula", "Ruth", "Valeria", "Julia", "Mireia", "Noelia" };
        static readonly string[] PlaceNames = { "la biblioteca", "la cafetería", "el laboratorio", "la residencia" };
        static readonly string[] ActivityNames = { "estudiando", "cenando", "en una videollamada", "leyendo", "escuchando música", "dibujando" };

        const int MaxAttempts = 50; // casos que se prueban con una semilla antes de rendirse

        // Genera un caso del nivel con esa semilla. Si un caso no encaja en el nivel se descarta y se
        // genera otro con el mismo Random, así la misma semilla sigue dando siempre el mismo caso
        // Devuelve null si ninguno encaja en MaxAttempts intentos (per si de cas)
        public static GeneratedCase Generate(Difficulty difficulty, int seed)
        {
            return Generate(LevelSettings.For(difficulty), seed);
        }

        // Lo mismo con los parámetros que se quiera. Las pruebas lo usan sin rango de dificultad
        public static GeneratedCase Generate(LevelSettings level, int seed)
        {
            System.Random random = new System.Random(seed);

            for (int attempt = 1; attempt <= MaxAttempts; attempt++)
            {
                CaseDefinition c = EmptyCase(level, random);
                Solution solution = HiddenSolution(c, random);
                List<Clue> candidates = CandidateClues(c, solution, random);
                if (!AddClues(c, candidates, level))
                    continue;
                RemoveExtraClues(c);

                // al quitar pistas puede subir el porcentaje de directas
                if (CountDirect(c) * 100 > level.MaxDirectPercent * c.Clues.Count)
                    continue;

                HumanResult human = HumanSolver.Solve(c);
                int cost = human.TotalCost();
                if (cost < level.MinCost || cost > level.MaxCost)
                    continue;
                // Como estoy añadiendo azar a los nombres a posteriori, se cambian cuando el caso ya vale, así cada semilla da el mismo caso que antes y los
                // experimentos siguen valiendo. Se resuelve otra vez para que los pasos salgan con los nombres nuevos                    
                GiveNames(c, random);
                human = HumanSolver.Solve(c);
                return new GeneratedCase(c, solution, seed, attempt, human);
            }
            return null;
        }

        // Caso sin pistas con los sospechosos y las actividades del nivel
        public static CaseDefinition EmptyCase(LevelSettings level, System.Random random)
        {
            CaseDefinition c = new CaseDefinition();
            c.Suspects.AddRange(Pick(SuspectNames, level.Suspects, random));
            c.Places.AddRange(PlaceNames);
            c.Activities.AddRange(Pick(ActivityNames, level.Suspects + level.ExtraActivities, random));
            c.CrimePlace = 0; // la biblioteca
            return c;
        }

        // Reparte un lugar y una actividad a cada sospechoso. Primero se elige al culpable y se
        // le pone en el lugar del robo, y los demás se reparten al azar el resto de lugares
        public static Solution HiddenSolution(CaseDefinition c, System.Random random)
        {
            int n = c.Suspects.Count;
            int[] placeOf = new int[n];
            int[] activityOf = new int[n];

            int culprit = random.Next(n);
            placeOf[culprit] = c.CrimePlace;

            List<int> places = new List<int>();
            for (int p = 0; p < c.Places.Count; p++)
            {
                if (p != c.CrimePlace)
                    places.Add(p);
            }
            Shuffle(places, random);
            int next = 0;
            for (int s = 0; s < n; s++)
            {
                if (s == culprit)
                    continue;
                placeOf[s] = places[next];
                next++;
            }

            // las actividades se barajan y cada sospechoso se queda una, las que sobran no las hace nadie
            List<int> activities = new List<int>();
            for (int a = 0; a < c.Activities.Count; a++)
                activities.Add(a);
            Shuffle(activities, random);
            for (int s = 0; s < n; s++)
                activityOf[s] = activities[s];

            return new Solution(placeOf, activityOf);
        }

        // Todas las pistas para la solución barajadas. Son las afirmaciones y negaciones
        // sobre cada sospechoso y las relaciones entre lugares y actividades, positivas y negativas
        // Falta la que diría quien estaba en la biblioteca porque resoldria el caso de golpe
        public static List<Clue> CandidateClues(CaseDefinition c, Solution solution, System.Random random)
        {
            List<Clue> clues = new List<Clue>();
            int culprit = solution.WhoWasIn(c.CrimePlace);

            for (int s = 0; s < c.Suspects.Count; s++)
            {
                for (int p = 0; p < c.Places.Count; p++)
                {
                    bool positive = solution.PlaceOf[s] == p;
                    if (positive && s == culprit)
                        continue;
                    clues.Add(new SuspectClue(s, Category.Place, p, positive));
                }
                for (int a = 0; a < c.Activities.Count; a++)
                    clues.Add(new SuspectClue(s, Category.Activity, a, solution.ActivityOf[s] == a));
            }

            for (int p = 0; p < c.Places.Count; p++)
            {
                int who = solution.WhoWasIn(p); // -1 si la sala está vacía
                for (int a = 0; a < c.Activities.Count; a++)
                    clues.Add(new RelationClue(p, a, who != -1 && solution.ActivityOf[who] == a));
            }

            Shuffle(clues, random);
            return clues;
        }

        // Afegeix pistes fins que el cas pasa sense ficar massa pistes directes
        public static bool AddClues(CaseDefinition c, List<Clue> candidates, LevelSettings level)
        {
            int direct = 0;
            foreach (Clue clue in candidates)
            {
                if (IsDirect(clue))
                {
                    if ((direct + 1) * 100 > level.MaxDirectPercent * (c.Clues.Count + 1))
                        continue;
                    direct++;
                }
                c.Clues.Add(clue);

                if (IsGood(c))
                    return true;
            }
            return false;
        }

        // Quita las pistas que sobran. Prueba a quitar cada una y si el caso sigue saliendo bien se queda fuera
        // Primero prueba con las directas
        public static void RemoveExtraClues(CaseDefinition c)
        {
            List<Clue> order = new List<Clue>();
            foreach (Clue clue in c.Clues)
            {
                if (IsDirect(clue))
                    order.Add(clue);
            }
            foreach (Clue clue in c.Clues)
            {
                if (!IsDirect(clue))
                    order.Add(clue);
            }

            foreach (Clue clue in order)
            {
                int index = c.Clues.IndexOf(clue);
                c.Clues.RemoveAt(index);
                if (!IsGood(c))
                    c.Clues.Insert(index, clue); // hacía falta y se vuelve a poner donde estaba
            }
        }

        // true si el cas te una solució i el solucionador huma arriba
        // si encara te més d'una solució ja ni es prova
        public static bool IsGood(CaseDefinition c)
        {
            return CompleteSolver.CountSolutions(c, 2) == 1 && HumanSolver.Solve(c).Solved;
        }

        // Cuantas afirmaciones directas tiene el caso
        public static int CountDirect(CaseDefinition c)
        {
            int count = 0;
            foreach (Clue clue in c.Clues)
            {
                if (IsDirect(clue))
                    count++;
            }
            return count;
        }

        // Una afirmación directa dice el lugar o la actividad de un sospechoso sin tener que pensar
        // Las negaciones y las relaciones son indirectas
        public static bool IsDirect(Clue clue)
        {
            SuspectClue suspectClue = clue as SuspectClue;
            return suspectClue != null && suspectClue.Positive;
        }

        // Nombres al azar para los sospechosos. Son dos chicos y dos chicas porque he hecho dos modelos de cada
        static void GiveNames(CaseDefinition c, System.Random random)
        {
            List<string> names = Pick(BoyNames, 2, random);
            names.AddRange(Pick(GirlNames, 2, random));
            while (names.Count > c.Suspects.Count)
                names.RemoveAt(random.Next(names.Count));
            Shuffle(names, random);
            for (int s = 0; s < c.Suspects.Count; s++)
                c.Suspects[s] = names[s];
        }

        // true si es nombre de chica el juego lo usa para darle un modelo de chica
        public static bool IsGirl(string name)
        {
            return System.Array.IndexOf(GirlNames, name) != -1;
        }

        // Quita nombres al azar hasta que quedan los que hacen falta
        static List<string> Pick(string[] names, int count, System.Random random)
        {
            List<string> list = new List<string>(names);
            while (list.Count > count)
                list.RemoveAt(random.Next(list.Count));
            return list;
        }

        // Fisher-Yates
        internal static void Shuffle<T>(List<T> list, System.Random random)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                T temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }
        }
    }
}