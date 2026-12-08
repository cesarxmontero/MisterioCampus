namespace Misterio.Core
{
    // Pista sobre un sospechoso concreto. Puede afirmar o negar
    // Por ejemplo "Luna estaba en la residencia" o "Josep no estaba en la biblioteca"
    public class SuspectClue : Clue
    {
        public int Suspect;
        public Category Category;
        public int Value;
        public bool Positive;

        public SuspectClue(int suspect, Category category, int value, bool positive)
        {
            Suspect = suspect;
            Category = category;
            Value = value;
            Positive = positive;
        }

        public override bool IsTrue(Solution solution)
        {
            bool matches = solution.Get(Suspect, Category) == Value;
            return matches == Positive;
        }

        public override bool Restrict(CaseGrid grid)
        {
            bool changed = false;
            for (int v = 0; v < grid.ValueCount(Category); v++)
            {
                // si afirma se quitan todos los demás valores, si niega solo ese
                bool remove = Positive ? v != Value : v == Value;
                if (remove && grid.Remove(Suspect, Category, v))
                    changed = true;
            }
            return changed;
        }

        public override string GetText(CaseDefinition c)
        {
            string text = c.Suspects[Suspect] + (Positive ? " estaba " : " no estaba ");
            if (Category == Category.Place)
                text += "en " + c.Places[Value];
            else
                text += c.Activities[Value];
            return text + ".";
        }

        // Si la dice el propio sospechoso va en primera persona
        public override string GetText(CaseDefinition c, int speaker)
        {
            string text = GetText(c);
            if (speaker == Suspect)
                text = "Yo" + text.Substring(c.Suspects[Suspect].Length);
            return text;
        }
    }
}