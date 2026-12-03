namespace Misterio.Core
{
    // Una pista que un sospechoso se guarda hasta que el jugador le demuestra algo
    public class Confrontation
    {
        public int Suspect;       // quién se la guarda
        public int Clue;          // la pista que da cuando se le contesta bien
        public int Target;        // de quién pregunta, puede ser él mismo
        public Category Category; // lo que pregunta, el lugar o la actividad
        public int Value;         // la respuesta buena

        public Confrontation(int suspect, int clue, int target, Category category, int value)
        {
            Suspect = suspect;
            Clue = clue;
            Target = target;
            Category = category;
            Value = value;
        }

        // Lo que pregunta
        public string Question(CaseDefinition c)
        {
            string who = "";
            if (Target != Suspect)
                who = " " + c.Suspects[Target];
            if (Category == Category.Place)
                return "dónde estaba" + who + " a las 23:00";
            return "qué hacía" + who + " a las 23:00";
        }
    }
}