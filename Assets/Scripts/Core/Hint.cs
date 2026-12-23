using System.Collections.Generic;

namespace Misterio.Core
{
    // La ayuda de la libreta. El solucionador humano sigue desde lo que ha tachado el jugador
    // solo con las pistas que ya tiene y dice la siguiente deducción
    public class Hint
    {
        public string Text;
        public bool Helps; // true si ha dicho algo del caso para contarla

        Hint(string text, bool helps)
        {
            Text = text;
            Helps = helps;
        }

        // found son las pistas encontradas y crossed lo tachado en la hoja [sospechoso, valor]
        public static Hint Next(CaseDefinition c, Solution solution, List<int> found, bool[,] crossedPlace, bool[,] crossedActivity)
        {
            CaseGrid grid = new CaseGrid(c.Suspects.Count, c.Places.Count, c.Activities.Count);
            for (int s = 0; s < c.Suspects.Count; s++)
            {
                // con algo mal tachado saldrían deducciones falsas
                if (crossedPlace[s, solution.PlaceOf[s]] || crossedActivity[s, solution.ActivityOf[s]])
                    return new Hint("Repasa la fila de " + c.Suspects[s] + ", has tachado algo que no toca.", true);
                Cross(grid, s, Category.Place, crossedPlace);
                Cross(grid, s, Category.Activity, crossedActivity);
            }

            // el mismo caso pero solo con las pistas encontradas
            CaseDefinition known = new CaseDefinition();
            known.Suspects = c.Suspects;
            known.Places = c.Places;
            known.Activities = c.Activities;
            known.CrimePlace = c.CrimePlace;
            foreach (int clue in found)
                known.Clues.Add(c.Clues[clue]);

            Step step = HumanSolver.NextStep(known, grid);
            if (step != null)
                return new Hint("Con esto puedes tachar algo. " + step.Text, true);
            if (HumanSolver.IsSolved(grid))
                return new Hint("Ya lo tienes todo. Rellena el informe.", false);
            return new Hint("Con lo que tienes no se puede sacar nada más. Busca otra pista o contesta a quien se guarde algo.", false);
        }

        static void Cross(CaseGrid grid, int suspect, Category category, bool[,] crossed)
        {
            for (int v = 0; v < crossed.GetLength(1); v++)
            {
                if (crossed[suspect, v])
                    grid.Remove(suspect, category, v);
            }
        }
    }
}