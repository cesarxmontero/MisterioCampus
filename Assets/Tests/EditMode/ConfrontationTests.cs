using System.Collections.Generic;
using Misterio.Core;
using NUnit.Framework;

namespace Misterio.Tests
{
    public class ConfrontationTests
    {
        // Lo mismo que hace el juego al empezar. Genera el caso reparte las pistas y elige las confrontaciones
        static List<Confrontation> Plan(Difficulty difficulty, int seed, out GeneratedCase generated, out CluePlacement placement)
        {
            generated = CaseGenerator.Generate(difficulty, seed);
            Assert.IsNotNull(generated, "semilla " + seed);
            placement = CluePlacement.Place(generated.Case, seed);
            Assert.IsNotNull(placement, "semilla " + seed);
            return Confrontations.Plan(generated.Case, placement, LevelSettings.For(difficulty).Confrontations, seed);
        }

        // true si con esas pistas el dato es seguro, porque ninguna solución que las cumple lo contradice
        // Se cuenta con la búsqueda exhaustiva 
        static bool IsCertain(CaseDefinition c, List<int> clues, Confrontation confrontation)
        {
            CaseDefinition test = ExampleCases.Empty(c.Suspects.Count, c.Places.Count, c.Activities.Count);
            test.CrimePlace = c.CrimePlace;
            foreach (int clue in clues)
                test.Clues.Add(c.Clues[clue]);
            test.Clues.Add(new SuspectClue(confrontation.Target, confrontation.Category, confrontation.Value, false));
            return BruteForce.Count(test) == 0;
        }

        [TestCase(Difficulty.Easy)]
        [TestCase(Difficulty.Normal)]
        [TestCase(Difficulty.Hard)]
        public void GeneratedCases_KeptCluesOpenOneAfterAnother(Difficulty difficulty)
        {
            int full = 0; // casos en los que se guardan todas las que pide el nivel
            for (int seed = 0; seed < 200; seed++)
            {
                GeneratedCase generated;
                CluePlacement placement;
                List<Confrontation> plan = Plan(difficulty, seed, out generated, out placement);
                CaseDefinition c = generated.Case;
                string where = difficulty + ", semilla " + seed;
                if (plan.Count == LevelSettings.For(difficulty).Confrontations)
                    full++;

                // al principio se ven todas menos las guardadas
                List<int> open = new List<int>();
                for (int i = 0; i < c.Clues.Count; i++)
                    open.Add(i);
                foreach (Confrontation confrontation in plan)
                    open.Remove(confrontation.Clue);

                foreach (Confrontation confrontation in plan)
                {
                    // es la segunda pista de quien se la guarda y el dato es verdad
                    List<int> clues = placement.BySuspect[confrontation.Suspect];
                    Assert.AreEqual(2, clues.Count, where);
                    Assert.AreEqual(confrontation.Clue, clues[1], where);
                    Assert.AreEqual(confrontation.Value, generated.Solution.Get(confrontation.Target, confrontation.Category), where);
                    if (confrontation.Category == Category.Place)
                        Assert.AreNotEqual(c.CrimePlace, confrontation.Value, where);

                    // no pregunta lo mismo que acaba de decir en su primera pista
                    SuspectClue own = c.Clues[clues[0]] as SuspectClue;
                    Assert.IsFalse(own != null && own.Positive && own.Suspect == confrontation.Target
                        && own.Category == confrontation.Category && own.Value == confrontation.Value, where);


                    // y se sabe con lo que ya está a la vista sin contar con ella ni con las que vienen después
                    Assert.IsTrue(IsCertain(c, open, confrontation), where);
                    open.Add(confrontation.Clue);
                }
            }
            Assert.IsTrue(full >= 160, difficulty + ", salen todas en " + full + " de 200");
        }

        [TestCase(Difficulty.Easy)]
        [TestCase(Difficulty.Normal)]
        [TestCase(Difficulty.Hard)]
        public void GeneratedCases_EveryClueStillOnce(Difficulty difficulty)
        {
            for (int seed = 0; seed < 200; seed++)
            {
                GeneratedCase generated;
                CluePlacement placement;
                Plan(difficulty, seed, out generated, out placement);
                string where = difficulty + ", semilla " + seed;

                int[] times = new int[generated.Case.Clues.Count];
                foreach (List<int> clues in placement.BySuspect)
                {
                    Assert.IsTrue(clues.Count == 1 || clues.Count == 2, where);
                    foreach (int clue in clues)
                        times[clue]++;
                }
                foreach (int clue in placement.BySlot)
                {
                    if (clue != -1)
                        times[clue]++;
                }
                foreach (int count in times)
                    Assert.AreEqual(1, count, where);
            }
        }

        [TestCase(Difficulty.Normal)]
        [TestCase(Difficulty.Hard)]
        public void GeneratedCases_NoTwoAskTheSame(Difficulty difficulty)
        {
            for (int seed = 0; seed < 200; seed++)
            {
                GeneratedCase generated;
                CluePlacement placement;
                List<Confrontation> plan = Plan(difficulty, seed, out generated, out placement);
                for (int i = 0; i < plan.Count; i++)
                {
                    for (int j = i + 1; j < plan.Count; j++)
                        Assert.IsFalse(plan[i].Target == plan[j].Target && plan[i].Category == plan[j].Category, difficulty + ", semilla " + seed);
                }
            }
        }

        [Test]
        public void SameSeed_SameConfrontations()
        {
            GeneratedCase generated;
            CluePlacement placement;
            List<Confrontation> first = Plan(Difficulty.Hard, 2026, out generated, out placement);
            List<Confrontation> second = Plan(Difficulty.Hard, 2026, out generated, out placement);

            Assert.AreEqual(first.Count, second.Count);
            for (int i = 0; i < first.Count; i++)
            {
                Assert.AreEqual(first[i].Suspect, second[i].Suspect);
                Assert.AreEqual(first[i].Clue, second[i].Clue);
                Assert.AreEqual(first[i].Target, second[i].Target);                
                Assert.AreEqual(first[i].Category, second[i].Category);
                Assert.AreEqual(first[i].Value, second[i].Value);
            }
        }

        [Test]
        public void GeneratedCases_AskAboutThemselvesAndAboutOthers()
        {
            int self = 0, others = 0;
            for (int seed = 0; seed < 200; seed++)
            {
                GeneratedCase generated;
                CluePlacement placement;
                foreach (Confrontation confrontation in Plan(Difficulty.Normal, seed, out generated, out placement))
                {
                    if (confrontation.Target == confrontation.Suspect)
                        self++;
                    else
                        others++;
                }
            }
            Assert.IsTrue(self > 0 && others > 0, "por sí mismo " + self + ", por otros " + others);
        }

        [Test]
        public void Question_SaysTheNameOnlyWhenItIsSomeoneElse()
        {
            CaseDefinition c = ExampleCases.Basic();
            Assert.AreEqual("dónde estaba a las 23:00", new Confrontation(0, 4, 0, Category.Place, 1).Question(c));
            Assert.AreEqual("qué hacía Luna a las 23:00", new Confrontation(0, 4, 2, Category.Activity, 1).Question(c));
        }

        [Test]
        public void NoEvidence_NothingToKeep()
        {
            // 4 pistas para 4 sospechosos, así que no queda ningún indicio que guardar
            CaseDefinition c = ExampleCases.Basic();
            c.Clues.RemoveRange(4, 3);
            CluePlacement placement = CluePlacement.Place(c, 7);

            Assert.AreEqual(0, Confrontations.Plan(c, placement, 2, 7).Count);
            foreach (List<int> clues in placement.BySuspect)
                Assert.AreEqual(1, clues.Count);
        }
    }
}