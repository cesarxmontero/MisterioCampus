namespace Misterio.Core
{
    // El informe final del jugador, dónde estaba y qué hacía cada sospechoso a las 23:00
    // -1 si todavía no lo ha puesto
    public class Report
    {
        public int[] PlaceOf;
        public int[] ActivityOf;

        public Report(int suspects)
        {
            PlaceOf = new int[suspects];
            ActivityOf = new int[suspects];
            for (int s = 0; s < suspects; s++)
            {
                PlaceOf[s] = -1;
                ActivityOf[s] = -1;
            }
        }

        // Por qué no se puede presentar todavía o null si ya se puede
        public string Problem(CaseDefinition c)
        {
            for (int s = 0; s < PlaceOf.Length; s++)
            {
                if (PlaceOf[s] == -1)
                    return "Falta dónde estaba " + c.Suspects[s] + ".";
                if (ActivityOf[s] == -1)
                    return "Falta qué hacía " + c.Suspects[s] + ".";
            }

            // cada uno en un sittio distinto y haciendo algo distinto
            for (int a = 0; a < PlaceOf.Length; a++)
            {
                for (int b = a + 1; b < PlaceOf.Length; b++)
                {
                    string both = c.Suspects[a] + " y " + c.Suspects[b] + " no pueden estar los dos ";
                    if (PlaceOf[a] == PlaceOf[b])
                        return both + "en " + c.Places[PlaceOf[a]] + ".";
                    if (ActivityOf[a] == ActivityOf[b])
                        return both + c.Activities[ActivityOf[a]] + ".";
                }
            }

            if (Culprit(c) == -1)
                return "Alguien tenía que estar en " + c.Places[c.CrimePlace] + ".";
            return null;
        }

        // A quién acusa el informe, al que esté en el lugar del robo. -1 si no hay nadie
        public int Culprit(CaseDefinition c)
        {
            for (int s = 0; s < PlaceOf.Length; s++)
            {
                if (PlaceOf[s] == c.CrimePlace)
                    return s;
            }
            return -1;
        }

        // Cuántos lugares y actividades no coinciden con la solución
        public int Mistakes(Solution solution)
        {
            int mistakes = 0;
            for (int s = 0; s < PlaceOf.Length; s++)
            {
                if (PlaceOf[s] != solution.PlaceOf[s])
                    mistakes++;
                if (ActivityOf[s] != solution.ActivityOf[s])
                    mistakes++;
            }
            return mistakes;
        }
    }
}