using System.Collections.Generic;

namespace Misterio.Core
{
    // Elige que pistas se guardan los sospechosos y que dato hay que demostrarles para que las den
    public static class Confrontations
    {
        const int MaxAttempts = 100; // repartos que se prueban antes de esconder una pista menos

        // Pasa count indicios a sospechosos que solo dan una pista, como segunda pista guardada
        // Si no sale con count prueba con menos. Cambia el reparto y devuelve las confrontaciones
        // en un orden en el que se pueden abrir una detrás de otra
        public static List<Confrontation> Plan(CaseDefinition c, CluePlacement placement, int count, int seed)
        {
            System.Random random = new System.Random(seed);
            List<int> holders = new List<int>(); // los que solo dan una pista
            for (int s = 0; s < placement.BySuspect.Length; s++)
            {
                if (placement.BySuspect[s].Count == 1)
                    holders.Add(s);
            }
            List<int> evidence = new List<int>(); // las pistas de los indicios
            foreach (int clue in placement.BySlot)
            {
                if (clue != -1)
                    evidence.Add(clue);
            }

            for (int k = System.Math.Min(count, System.Math.Min(holders.Count, evidence.Count)); k > 0; k--)
            {
                for (int attempt = 0; attempt < MaxAttempts; attempt++)
                {
                    CaseGenerator.Shuffle(holders, random);
                    CaseGenerator.Shuffle(evidence, random);
                    List<Confrontation> plan = TryPlan(c, placement, holders.GetRange(0, k), evidence.GetRange(0, k));
                    if (plan != null)
                    {
                        Apply(placement, plan);
                        return plan;
                    }
                }
            }
            return new List<Confrontation>();
        }

        // Abre las pistas guardadas una a una, cada vez la de alguien de quien ya se puede deducir
        static List<Confrontation> TryPlan(CaseDefinition c, CluePlacement placement, List<int> holders, List<int> kept)
        {
            List<int> open = new List<int>(); // las pistas a la vista
            for (int i = 0; i < c.Clues.Count; i++)
            {
                if (!kept.Contains(i))
                    open.Add(i);
            }
            List<int> waiting = new List<int>(); // posiciones de holders y kept que faltan por abrir
            for (int i = 0; i < holders.Count; i++)
                waiting.Add(i);

            List<Confrontation> plan = new List<Confrontation>();
            while (waiting.Count > 0)
            {
                CaseGrid grid = HumanSolver.Deduce(WithClues(c, open));
                Confrontation next = null;
                int done = -1;
                foreach (int i in waiting)
                {
                    next = MakeIfKnown(c, placement, grid, holders[i], kept[i]);
                    if (next != null)
                    {
                        done = i;
                        break;
                    }
                }
                if (next == null)
                    return null; // atascado
                waiting.Remove(done);
                plan.Add(next);
                open.Add(next.Clue);
            }
            return plan;
        }

        // La confrontación con un dato del sospechoso que ya se sabe con lo deducido. 
        // La biblioteca no se puede pedir por temas narrativos
        static Confrontation MakeIfKnown(CaseDefinition c, CluePlacement placement, CaseGrid grid, int suspect, int clue)
        {
            int place = grid.OnlyOption(suspect, Category.Place);
            if (place != -1 && place != c.CrimePlace && !SaysIt(c, placement, suspect, Category.Place, place))
                return new Confrontation(suspect, clue, Category.Place, place);
            int activity = grid.OnlyOption(suspect, Category.Activity);
            if (activity != -1 && !SaysIt(c, placement, suspect, Category.Activity, activity))
                return new Confrontation(suspect, clue, Category.Activity, activity);
            return null;
        }

        // true si es lo que dice el sospechoso de sí mismo en la pista que ya da (no tiene sentido)
        static bool SaysIt(CaseDefinition c, CluePlacement placement, int suspect, Category category, int value)
        {
            SuspectClue own = c.Clues[placement.BySuspect[suspect][0]] as SuspectClue;
            return own != null && own.Positive && own.Suspect == suspect && own.Category == category && own.Value == value;
        }

        // Cada pista guardada sale de su hueco y pasa a ser la segunda de su sospechoso
        static void Apply(CluePlacement placement, List<Confrontation> plan)
        {
            foreach (Confrontation confrontation in plan)
            {
                placement.BySuspect[confrontation.Suspect].Add(confrontation.Clue);
                for (int r = 0; r < placement.BySlot.GetLength(0); r++)
                {
                    for (int i = 0; i < placement.BySlot.GetLength(1); i++)
                    {
                        if (placement.BySlot[r, i] == confrontation.Clue)
                            placement.BySlot[r, i] = -1;
                    }
                }
            }
        }

        // El mismo caso solo con esas pistas
        static CaseDefinition WithClues(CaseDefinition c, List<int> clues)
        {
            CaseDefinition copy = new CaseDefinition();
            copy.Suspects = c.Suspects;
            copy.Places = c.Places;
            copy.Activities = c.Activities;
            copy.CrimePlace = c.CrimePlace;
            foreach (int clue in clues)
                copy.Clues.Add(c.Clues[clue]);
            return copy;
        }
    }
}