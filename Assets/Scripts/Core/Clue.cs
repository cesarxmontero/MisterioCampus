namespace Misterio.Core
{
    // Clase base de todas las pistas
    public abstract class Clue
    {
        // true si la pista se cumple en esa solución
        public abstract bool IsTrue(Solution solution);

        // Quita de la cuadrícula las opciones que la pista hace imposibles
        // Devuelve true si ha quitado alguna
        public abstract bool Restrict(CaseGrid grid);

        // Frase que lee el jugador
        public abstract string GetText(CaseDefinition c);

        // La frase dicha por un sospechoso, por defecto la misma
        public virtual string GetText(CaseDefinition c, int speaker)
        {
            return GetText(c);
        }
    }
}