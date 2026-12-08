using System.Collections.Generic;

namespace Misterio.Core
{
    // Elige qué pistas se guardan los sospechosos y qué dato preguntan para darlas
    public static class Confrontations
    {
        const int MaxAttempts = 100; // repartos que se prueban antes de esconder una pista menos
        static readonly Category[] Categories = { Category.Place, Category.Activity };
        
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
                    List<Confrontation> plan = TryPlan(c, placement, holders.GetRange(0, k), evidence.GetRange(0, k), random);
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
        static List<Confrontation> TryPlan(CaseDefinition c, CluePlacement placement, List<int> holders, List<int> kept, System.Random random)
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
                    next = Choose(c, placement, grid, open, plan, holders[i], kept[i], random);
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

        // Elige qué pregunta el sospechoso
        static Confrontation Choose(CaseDefinition c, CluePlacement placement, CaseGrid grid, List<int> open, List<Confrontation> plan, int holder, int clue, System.Random random)
        {
            List<Confrontation> deduced = new List<Confrontation>();
            List<Confrontation> stated = new List<Confrontation>();
            for (int target = 0; target < c.Suspects.Count; target++)
            {
                foreach (Category category in Categories)
                {
                    int value = grid.OnlyOption(target, category);
                    if (value == -1 || (category == Category.Place && value == c.CrimePlace))
                        continue;
                    if (Asked(plan, target, category))
                        continue;
                    if (Stated(c, placement.BySuspect[holder], target, category, value))
                        continue;
                    Confrontation option = new Confrontation(holder, clue, target, category, value);
                    if (Stated(c, open, target, category, value))
                        stated.Add(option);
                    else
                        deduced.Add(option);
                }
            }
            if (deduced.Count > 0)
                return deduced[random.Next(deduced.Count)];
            if (stated.Count > 0)
                return stated[random.Next(stated.Count)];
            return null;
        }

        // true si alguien del plan ya pregunta eso
        static bool Asked(List<Confrontation> plan, int target, Category category)
        {
            foreach (Confrontation other in plan)
            {
                if (other.Target == target && other.Category == category)
                    return true;
            }
            return false;
        }

        // true si alguna de esas pistas lo dice tal cual
        static bool Stated(CaseDefinition c, List<int> clues, int target, Category category, int value)
        {
            foreach (int i in clues)
            {
                SuspectClue clue = c.Clues[i] as SuspectClue;
                if (clue != null && clue.Positive && clue.Suspect == target && clue.Category == category && clue.Value == value)
                    return true;
            }
            return false;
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