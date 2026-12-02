namespace Misterio.Core
{
    // Una pista que un sospechoso se guarda hasta que el jugador le demuestra que sabe algo 
    public class Confrontation
    {
        public int Suspect;       // quién se la guarda
        public int Clue;          // la pista que da cuando se le confronta bien
        public Category Category; // lo que hay que demostrarle (lugar o actividad)
        public int Value;

        public Confrontation(int suspect, int clue, Category category, int value)
        {
            Suspect = suspect;
            Clue = clue;
            Category = category;
            Value = value;
        }

        // Lo que tiene que saber el jugador
        public string Question()
        {
            if (Category == Category.Place)
                return "dónde estaba a las 23:00";
            return "qué hacía a las 23:00";
        }
    }
}